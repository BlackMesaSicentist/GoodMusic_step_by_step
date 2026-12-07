# AppMvc explanations

`AppMvc` is the ASP.NET Core **MVC** front-end of the GoodMusic solution (.NET 10). Pages are rendered on the server with Razor views; controllers handle requests and call the shared service layer (`Services` → `DbRepos` → `DbContext` → database).
This document describes the code as it is in branch **`12-edit-list-item`**, with the emphasis on what this branch adds compared with the previous branch, `11-del-list-item`.

---

## 1. This branch: Editing and creating a music group with the InputModel pattern (compared with `11-del-list-item`)

### Purpose
Until now the list pages could show and delete groups. This branch adds **one page that both edits an existing group and creates a new one** – `EditGroup`. The user can change the group's name, genre and established year, and sees the group's **artists** and **albums** as lists. Each list row has an **Edit** button, which is a deliberately empty placeholder for a later exercise, and a **Del** button that deletes the artist or album after a modal confirmation (see *Deleting an artist or album* below). Nothing about the group's own fields is written to the database until the user presses **Save**, and Save only writes the group's own fields. The page is built on the **InputModel pattern**: the whole editable state lives in the form and is posted back and forth, and the server only touches the database at the very end.

### Differences at a glance

| File | Previous branch | This branch |
|---|---|---|
| [Controllers/GroupController.cs](AppMvc/Controllers/GroupController.cs) | `ListOfGroups`, `DeleteGroup`, `SearchGroup`, `ViewGroup` | + **3 actions** for the edit page: `EditGroup(Guid? id)` (GET) and the POST actions `Undo`, `Save` |
| [ViewModels/EditGroup.cs](AppMvc/ViewModels/EditGroup.cs) | – | **new** view model with the nested **InputModel** classes `MusicGroupIM`, `ArtistIM`, `AlbumIM` and the `StatusIM` enum |
| [Views/Group/EditGroup.cshtml](AppMvc/Views/Group/EditGroup.cshtml) | – | **new** edit/create form |
| [Views/Group/ListOfGroups.cshtml](AppMvc/Views/Group/ListOfGroups.cshtml) | *Del* button per row | + **New** button in the header and **Edit** button per row (links to `EditGroup`) |
| [Views/Group/ViewGroup.cshtml](AppMvc/Views/Group/ViewGroup.cshtml) | read-only details | + an **edit icon** next to the heading (link to `EditGroup/<id>`) |

The service and repository layers are unchanged – create and update methods for music groups already existed. `SeidoHelpers.IsValidPartially(...)` and `PopulateSelectList<TEnum>()` (in `SeidoHelpers/`) are used here for the first time.

### The idea: the InputModel pattern

A page that edits an object should not hit the database on every user action, because the user may still press *Undo* or leave. The pattern used here solves this **without server-side session state**:

1. **InputModel classes** (`MusicGroupIM`, `ArtistIM`, `AlbumIM`) are small classes that hold *only* the properties of the real model that the form binds to, plus validation attributes on the editable group fields.
2. **Every input of the InputModel is in the form.** Values the user cannot edit directly (ids, and the artists' and albums' names/years) are written as **hidden fields** (`<input type="hidden" …>`). The comment in the code says it: *"EVERY property must be bound to an `<input>` tag in the `<form>`"*.
3. **Every button posts the whole form.** The model binder rebuilds the entire InputModel from the posted fields, the action works on it and renders the same view again. The browser always holds the complete current state.
4. **`Save`** is the only action that writes to the database; **`Undo`** discards the in-memory changes by re-reading the group from the database.

#### The `StatusIM` flag – create or edit
```csharp
public enum StatusIM { Unknown, Unchanged, Inserted }
```
| Status | Set by | At *Save* |
|---|---|---|
| `Unchanged` | the constructor that copies a database object into the InputModel | the group is updated |
| `Inserted` | `EditGroup` without id (a new group) | the group is created, then updated |

`StatusIM` exists only on `MusicGroupIM`. Artists and albums are display-only and carry no status.

### The view model – `ViewModels/EditGroup.cs`
```csharp
public class EditGroup
{
    public MusicGroupIM MusicGroupInput { get; set; }
    public string PageHeader { get; set; }                       // kept between posts in a hidden field
    public List<SelectListItem> GenreItems { get; set; } = new List<SelectListItem>().PopulateSelectList<MusicGenre>();
    public ModelValidationResult ValidationResult { get; set; } = new ModelValidationResult(false, null, null);

    public enum StatusIM { … }
    public class ArtistIM { … }   public class AlbumIM { … }   public class MusicGroupIM { … }
}
```
- **`MusicGroupIM`** – `StatusIM`, `MusicGroupId`, `Name` (`[Required]`), `EstablishedYear` (`[YearUpToNow(1900)]` – 1900 up to the current year), `Genre` (`MusicGenre?`, `[Required]`) and the lists `Albums` and `Artists`. `Genre` is nullable + required on purpose: on a new group no genre is pre-selected and the user must make an active choice.
- **`ArtistIM` / `AlbumIM`** – only the id and the displayed values (`ArtistId`, `FirstName`, `LastName` / `AlbumId`, `AlbumName`, `ReleaseYear`), no validation and no status. They have a parameterless constructor (for the model binder) and a constructor from the database model (`ArtistIM(IArtist)`, `AlbumIM(IAlbum)`). They are filled from the group at GET and then only carried along in hidden fields.
- **`UpdateModel(model)` / `CreateCUdto()`** on `MusicGroupIM` – the way back: `UpdateModel` copies InputModel values onto a model read from the database (for update), `CreateCUdto()` makes a Create DTO with `Id = null` (for insert).
- **`GenreItems`** – the `<select>` options, generated from the `MusicGenre` enum by the extension method `PopulateSelectList<MusicGenre>()`. They are **not posted**, so the list is rebuilt in the property initializer every time the view model is instantiated (before every GET and POST).
- **`ValidationResult`** – the list of error messages that the action fills when a *partial* validation fails (see below).
- The view model is a plain class: it is an action parameter, so MVC binds its public properties from the form without `[BindProperty]`.

### Request flows

```
(1) Opening the page
GET /Group/EditGroup/<guid>   or   /Group/EditGroup  (no id = create)
   └─ EditGroup(Guid? id)
        ├─ id given:   ReadMusicGroupAsync(id, flat:false) → new MusicGroupIM(mg.Item)   PageHeader = "Edit details of a music group"
        └─ no id:      new MusicGroupIM { StatusIM = Inserted, Genre = null }            PageHeader = "Create a new a music group"
      → View(vm)   (no database writes)

(2) Undo                               POST /Group/Undo
   ReadMusicGroupAsync(vm.MusicGroupInput.MusicGroupId) → vm.MusicGroupInput = new MusicGroupIM(mg.Item); ModelState.Clear(); View

(3) Save                               POST /Group/Save
   validate group fields → (create group if Inserted) → read the group → update the group's own fields → 302 redirect
```
Both POST actions carry `[HttpPost] [ValidateAntiForgeryToken]`; the form tag helper adds the token, and a POST without it is rejected with `400`.

### The artist and album lists
Under the group fields the page shows two lists, *Artists* (name) and *Albums* (name, release year). Each row has an **Edit** button (`type="button"` with no handler, a placeholder for a later exercise) and a **Del** button. The rows carry the artist/album values in hidden fields so that the lists survive a re-render after a failed validation on *Save*.

### Deleting an artist or album
The **Del** buttons use the same pattern as the delete in the list of groups: the button (`type="button"`) opens a Bootstrap modal and carries `data-seido-modal-body` (the text, e.g. *"Freddie Mercury is about to be deleted."*) and `data-seido-selected-item-id` (the id). `select-list-items.js` copies the id into the hidden inputs `artistId` and `albumId` (both are filled, each action reads only its own), and `modals.js` writes the text into the modal. There are two modals, `delArtistModal` and `delAlbumModal`, both inside the `<form>`; their **Ok** button posts to `Group/DeleteArtist` or `Group/DeleteAlbum`.

The actions `DeleteArtist(Guid artistId, EditGroup vm)` and `DeleteAlbum(Guid albumId, EditGroup vm)` delete **in the database at once** with `IArtistsService` / `IAlbumsService`, read the group again, replace `vm.MusicGroupInput.Artists` and `Albums` with what is left (private `ReloadListsAsync`) and return `View("EditGroup", vm)`. There is no redirect, so unsaved edits of the group's name, genre and year stay in the form. `ModelState.Clear()` is not needed: the hidden inputs of the rows have an explicit `value="@Model.…"`, which wins over ModelState. **Undo** cannot bring a deleted item back. Deleting an id that no longer exists throws (HTTP 500).

### The actions in detail

**`EditGroup(Guid? id)` (GET)** – shown in flow (1). `Guid?` makes the id optional, which is what lets one action serve both *edit* and *create*: *New* in the list links to `/Group/EditGroup` (no id), *Edit* to `/Group/EditGroup/<guid>`. A new group has empty artist and album lists.

**`Undo`** – re-reads the group from the database and rebuilds the InputModel. **`ModelState.Clear()`** is essential here: MVC's tag helpers show the *posted* values (from ModelState) in preference to the model's values, so without clearing the page would still show the discarded edits.

#### Partial validation – `IsValidPartially`
The data annotations (`[Required]`, `[Range]`) are checked by the model binder for **the whole posted model, on every post**. `ModelState.IsValid` covers every bound property, not just the ones the pressed button cares about. `IsValidPartially(out result, keys)` (in `SeidoHelpers/SeidoHelpers.cs`) filters the ModelState errors to the **keys named by the action** and returns their messages in `ModelValidationResult`. `Save` names the group's name, year and genre. The view lists the messages in red alert boxes (server-side fallback) and each input has an `asp-validation-for` span for client-side jQuery validation (`_ValidationScriptsPartial` in the `script` section).

Verified messages: *"You must provide a year between 1900 and 2026"* (the upper limit is the current year), *"You must provide a group name"*, *"You must select a music genre"* (a new group saved without filling the form gives the name, genre and year messages).

#### `Save`
```csharp
if (!ModelState.IsValidPartially(out validationResult, { Name, EstablishedYear, Genre })) { … return View(…); }

if (vm.MusicGroupInput.StatusIM == StatusIM.Inserted)                       // create mode
{
    var newMg = await _mg_service.CreateMusicGroupAsync(vm.MusicGroupInput.CreateCUdto());
    vm.MusicGroupInput.MusicGroupId = newMg.Item.MusicGroupId;              // the id is created by the database layer
}
var mg = (await _mg_service.ReadMusicGroupAsync(vm.MusicGroupInput.MusicGroupId, false)).Item;
mg = vm.MusicGroupInput.UpdateModel(mg);    // the group's own fields
await _mg_service.UpdateMusicGroupAsync(new MusicGroupCUdto(mg));

return Inserted ? RedirectToAction("ListOfGroups") : RedirectToAction("ViewGroup", new { id = vm.MusicGroupInput.MusicGroupId });
```
- Only the group's own fields are saved by Save. Artists and albums are deleted separately (see above), never created or updated.
- A successful Save ends with a redirect (Post/Redirect/Get): after *creating*, to the list; after *editing*, to the group's detail page.

### Known limitations
- **Year validation (minor caveat):** valid years run from 1900 up to the current year, implemented by the attribute `[YearUpToNow(1900)]` (in `SeidoHelpers/SeidoHelpers.cs`) on the group's `EstablishedYear`. Attribute arguments must be compile-time constants, so the attribute derives from `RangeAttribute` and passes `DateTime.Now.Year` to the base constructor; the error text is the template *"You must provide a year between {1} and {2}"*. Because it is still a `RangeAttribute`, the jQuery client-side validation works unchanged (the inputs get `data-val-range-min="1900"` and `data-val-range-max="2026"`). The upper limit is fixed when the attribute is first used, i.e. once per application start (a long-running site would pick up a new year at its next restart).
- **Created groups do not show up in the list:** a new group is saved as *unseeded* (`Seeded = false`), while the list only shows seeded groups (`UseSeeds = true`); it can be found by unchecking *Use seeded data* and searching, and is counted as "unseeded" in the data overview.
- **Unknown ids:** `ReadMusicGroupAsync` throws for an id that does not exist (HTTP 500).
- **No concurrency check and no authorization:** two users editing the same group overwrite each other (last Save wins), and anyone who can reach the page can edit.
- The edit page has no *Cancel* link; leaving the page simply discards the in-memory changes.

### Trying it
1. Open **Famous groups** and click **Edit** on a row (or the pencil icon on a group's detail page).
2. Change the name, genre or year. The artists and albums are listed. Press **Del** on one, confirm with **Ok**, and it is deleted at once while your unsaved edits stay; **Edit** does nothing yet.
3. Press the **save** icon in the heading: you are returned to the group's detail page with the changes. Press the **undo** icon instead to discard the unsaved changes.
4. Press **New** in the list header to create a group: fill name, genre and year and press **save**.

---

## 2. Application structure (current)

```
AppMvc/
├── AppMvc.csproj                 References Configuration, Encryptions, Models, Services; Nullable disabled
├── Program.cs                    DI registrations, HTTP pipeline, aliases /version /static /rock /queen
├── appsettings.json              Secrets, DatabaseConnections and DataService settings
├── app-seeds.json                Source data for SeedGenerator
├── Properties/launchSettings.json  Profiles http :5204, https :7029, IIS Express
├── Controllers/
│   ├── HomeController.cs         Index, DataSourceInfo, Error
│   ├── SeedController.cs         Seed (GET/POST)
│   └── GroupController.cs        ListOfGroups, SearchGroup, DeleteGroup, ViewGroup, EditGroup + 8 edit POST actions
├── ViewModels/                   Error.cs, Seed.cs, DataSourceInfo.cs, ListOfGroups.cs, ViewGroup.cs, EditGroup.cs (InputModels)
├── SeidoHelpers/SeidoHelpers.cs  IsValidPartially(...), PopulateSelectList<TEnum>()
├── Views/
│   ├── _ViewImports.cshtml       @using AppMvc / AppMvc.ViewModels + tag helpers
│   ├── _ViewStart.cshtml         Sets _Layout
│   ├── Home/                     Index.cshtml, DataSourceInfo.cshtml
│   ├── Group/                    ListOfGroups.cshtml, ViewGroup.cshtml, EditGroup.cshtml
│   ├── Seed/Seed.cshtml          Seed form
│   └── Shared/                   _Layout.cshtml (+ .css), Error.cshtml, _ValidationScriptsPartial.cshtml
└── wwwroot/                      index.html, css/ (incl. grid.css), js/seido/ (modals.js, select-list-items.js), favicon_io/, lib/ (Bootstrap, jQuery, jquery-validation)
```

### [Program.cs](AppMvc/Program.cs)
- **Services:** `AddControllersWithViews()`; `AddSecrets(env)` (user secrets or Azure Key Vault, chosen by `ApplicationSecrets:SecretStorage`); `AddEncryptions`; `AddDatabaseConnections`; `AddUserBasedDbContext`; `AddVersionInfo` and `AddEnvironmentInfo`; a named `HttpClient` "MusicWebApi" (`DataService:WebApiBaseUri`); scoped DbRepos and services (`IAdminService`→`AdminServiceDb`, `IMusicGroupsService`→`MusicGroupsServiceDb`, `IAlbumsService`→`AlbumsServiceDb`, `IArtistsService`→`ArtistsServiceDb`).
- **Pipeline:** `UseHsts` + `UseExceptionHandler("/Home/Error")` outside Development, `UseHttpsRedirection`, `UseStaticFiles`, `UseRouting`, `UseAuthentication`, `UseAuthorization`, `MapDefaultControllerRoute()`; aliases `/version` (JSON with version info), `/static` (redirect to `/index.html`), `/rock` and `/queen` (redirects to filtered lists).

### [appsettings.json](AppMvc/appsettings.json)
`ApplicationSecrets:SecretStorage`, `DatabaseConnections` (`DefaultDataUser`, `MigrationUser`, `UseDataSetWithTag`) and `DataService` (`DataSource`, `WebApiBaseUri`). Connection strings and credentials are kept in secrets.

### Layout and footer
`_Layout.cshtml` is the common page frame: favicons, Bootstrap and extra CSS, an SVG icon sprite (including the *edit*, *undo* and *save* icons used on the edit page), header menu (*Home*, *Static*, *Data overview*, *Famous groups*, *Seed*), three reusable Bootstrap modals, a footer showing **Environment**, **Secret** (source and id) and **Data** (active data set tag and default data user) from `IOptions<EnvironmentOptions>`, and the scripts (Bootstrap, jQuery, `modals.js`, `select-list-items.js`). No credentials are displayed.

### List, search, delete and detail pages
- The list is read one page (10 groups) at a time (`pageNumber = pagenr`, `pageSize = 10`; the database applies `Skip/Take` and returns the total count too). Page numbers are zero-based in the URL and 1-based on screen. The search form posts `SearchFilter` and `UseSeeds` to `SearchGroup`; page links are GET links that carry `pagenr` and `search`.
- *Del* opens a confirmation modal and posts `DeleteGroup`, which deletes and then redirects back to the same page of the (filtered) list.
- Each group name links to `ViewGroup(Guid id)` (`/Group/ViewGroup/<guid>`), which shows the group with its artists and albums read-only.

### Data overview and Seed pages
- `HomeController.DataSourceInfo()` calls `IAdminService.GuestInfoAsync()` and shows six counters (seeded/unseeded music groups, albums, artists) from the database view `gstusr.vwInfoDb`.
- `SeedController` + `Views/Seed/Seed.cshtml`: `GET /Seed/Seed` shows the current number of groups; the POST (protected by `[ValidateAntiForgeryToken]`) optionally removes all data, calls `SeedAsync(n)` (`SeedGenerator` + `app-seeds.json`) and redirects to the data overview.

---

## 3. Context and next steps

- `AppMvc` and [AppRazor](apprazor-explanations.md) offer the same features on top of the same service layer; they differ in the page model (controllers/views here, Razor Pages there).
- Next: authentication and authorization with the prepared pipeline – creating, editing and deleting should be restricted to authorised users – and hardening the edit page (the limitations above).
