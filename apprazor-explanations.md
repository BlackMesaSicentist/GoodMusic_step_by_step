# AppRazor explanations

`AppRazor` is the ASP.NET Core **Razor Pages** front-end of the GoodMusic solution (.NET 10). Each page is a `.cshtml` template plus a PageModel class with handlers (`OnGetAsync`, `OnPostAsync`, ...), and pages call the shared service layer (`Services` → `DbRepos` → `DbContext` → database).
This document describes the code as it is in branch **`12-edit-list-item`**, with the emphasis on what this branch adds compared with the previous branch, `11-del-list-item`. The same feature exists in [AppMvc](appmvc-explanations.md); differences are pointed out.

---

## 1. This branch: Editing and creating a music group with the InputModel pattern (compared with `11-del-list-item`)

### Purpose
Until now the list pages could show and delete groups. This branch adds **one page that both edits an existing group and creates a new one** – `Members/EditGroup`. The user can change the group's name, genre and established year, and sees the group's **artists** and **albums** as lists. Each list row has an **Edit** button, which is a deliberately empty placeholder for a later exercise, and a **Del** button that deletes the artist or album after a modal confirmation (see *Deleting an artist or album* below). Nothing about the group's own fields is written to the database until the user presses **Save**, and Save only writes the group's own fields. The page is built on the **InputModel pattern**: the whole editable state lives in the form and is posted back and forth, and the server only touches the database at the very end.

### Differences at a glance

| File | Previous branch | This branch |
|---|---|---|
| [Pages/Members/EditGroup.cshtml.cs](AppRazor/Pages/Members/EditGroup.cshtml.cs) | – | **new** PageModel `EditGroupModel`: handlers `OnGetAsync(Guid? id)`, `OnPostUndoAsync`, `OnPostSaveAsync`; nested **InputModel** classes `MusicGroupIM`, `ArtistIM`, `AlbumIM` and the `StatusIM` enum |
| [Pages/Members/EditGroup.cshtml](AppRazor/Pages/Members/EditGroup.cshtml) | – | **new** edit/create form (route `/Members/EditGroup`) |
| [Pages/ListOfGroups.cshtml](AppRazor/Pages/ListOfGroups.cshtml) | *Del* button per row | + **New** button in the header and **Edit** button per row (links to `/Members/EditGroup`) |
| [Pages/ViewGroup.cshtml](AppRazor/Pages/ViewGroup.cshtml) | read-only details | + an **edit icon** next to the heading (link to `/Members/EditGroup?id=<id>`) |

The service and repository layers are unchanged – create and update methods for music groups already existed. `SeidoHelpers.IsValidPartially(...)` and `PopulateSelectList<TEnum>()` (in `SeidoHelpers/`) are used here for the first time. The page lives in the **`Members`** folder – the place intended for pages that will later require a signed-in user.

### The idea: the InputModel pattern

A page that edits an object should not hit the database on every user action, because the user may still press *Undo* or leave. The pattern used here solves this **without server-side session state**:

1. **InputModel classes** (`MusicGroupIM`, `ArtistIM`, `AlbumIM`) are small classes that hold *only* the properties of the real model that the form binds to, plus validation attributes on the editable group fields.
2. **Every input of the InputModel is in the form.** Values the user cannot edit directly (ids, and the artists' and albums' names/years) are written as **hidden fields** (`<input type="hidden" …>`). The comment in the code says it: *"EVERY property must be bound to an `<input>` tag in the `<form>`"*.
3. **Every button posts the whole form.** Razor Pages rebuilds the entire InputModel from the posted fields (`[BindProperty]`), the handler works on it and renders the same page again. The browser always holds the complete current state.
4. **`Save`** is the only handler that writes to the database; **`Undo`** discards the in-memory changes by re-reading the group from the database.

#### The `StatusIM` flag – create or edit
```csharp
public enum StatusIM { Unknown, Unchanged, Inserted }
```
| Status | Set by | At *Save* |
|---|---|---|
| `Unchanged` | the constructor that copies a database object into the InputModel | the group is updated |
| `Inserted` | `OnGetAsync` without id (a new group) | the group is created, then updated |

`StatusIM` exists only on `MusicGroupIM`. Artists and albums are display-only and carry no status.

### The PageModel – `EditGroupModel`
```csharp
public class EditGroupModel : PageModel
{
    [BindProperty] public MusicGroupIM MusicGroupInput { get; set; }
    [BindProperty] public string PageHeader { get; set; }                  // kept between posts in a hidden field
    public List<SelectListItem> GenreItems { get; set; } = new List<SelectListItem>().PopulateSelectList<MusicGenre>();
    public ModelValidationResult ValidationResult { get; set; } = new ModelValidationResult(false, null, null);

    // handlers …
    // nested types: StatusIM, ArtistIM, AlbumIM, MusicGroupIM
}
```
- **`[BindProperty]`** on `MusicGroupInput` and `PageHeader` is what makes Razor Pages rebuild the InputModel from the posted form **before** the handler runs; the handlers then simply work on `MusicGroupInput`. (In AppMvc the same object arrives as an action parameter.) `GenreItems` and `ValidationResult` are not posted.
- **The InputModel classes are nested** in the PageModel: `MusicGroupIM`, `ArtistIM`, `AlbumIM` and `StatusIM` – the PageModel is handler, view model and home of the InputModel at once. AppMvc has them in `ViewModels/EditGroup.cs`.
- **`MusicGroupIM`** – `StatusIM`, `MusicGroupId`, `Name` (`[Required]`), `EstablishedYear` (`[YearUpToNow(1900)]` – 1900 up to the current year), `Genre` (`MusicGenre?`, `[Required]`) and the lists `Albums` and `Artists`. `Genre` is nullable + required on purpose: on a new group no genre is pre-selected and the user must make an active choice.
- **`ArtistIM` / `AlbumIM`** – only the id and the displayed values (`ArtistId`, `FirstName`, `LastName` / `AlbumId`, `AlbumName`, `ReleaseYear`), no validation and no status. They have a parameterless constructor (for the model binder) and a constructor from the model interface (`IArtist` / `IAlbum`). They are filled from the group at GET and then only carried along in hidden fields.
- **`UpdateModel(model)` / `CreateCUdto()`** on `MusicGroupIM` – the way back: `UpdateModel` copies InputModel values onto a model read from the database (for update), `CreateCUdto()` makes a Create DTO with `Id = null` (for insert).
- **`GenreItems`** – the `<select>` options, generated from the `MusicGenre` enum by `PopulateSelectList<MusicGenre>()`. They are **not posted**, so the list is rebuilt in the property initializer every time the PageModel is instantiated (before every GET and POST).

### Request flows

```
(1) Opening the page
GET /Members/EditGroup?id=<guid>      or      /Members/EditGroup   (no id = create)
   └─ OnGetAsync(Guid? id)
        ├─ id given:   ReadMusicGroupAsync(id, flat:false) → MusicGroupInput = new MusicGroupIM(mg.Item)    PageHeader = "Edit details of a music group"
        └─ no id:      MusicGroupInput = new MusicGroupIM { StatusIM = Inserted, Genre = null }              PageHeader = "Create a new a music group"
      → Page()   (no database writes)

(2) Undo                               POST /Members/EditGroup?handler=Undo
   ReadMusicGroupAsync(MusicGroupInput.MusicGroupId) → MusicGroupInput = new MusicGroupIM(mg.Item); ModelState.Clear(); Page()

(3) Save                               POST /Members/EditGroup?handler=Save
   validate group fields → (create group if Inserted) → read the group → update the group's own fields → 302 redirect
```
- **Handler selection:** each button has `asp-page-handler="<Name>"`, which renders `formaction="/Members/EditGroup?handler=<Name>"`; Razor Pages runs `OnPost<Name>[Async]`. `Save` ↔ `OnPostSaveAsync` – handlers that call the service are `async` with the `Async` suffix.
- **Antiforgery:** Razor Pages validates the token on every POST automatically (the form tag helper adds it); a POST without it is rejected with `400`.

### The artist and album lists
Under the group fields the page shows two lists, *Artists* (name) and *Albums* (name, release year). Each row has an **Edit** button (`type="button"` with no handler, a placeholder for a later exercise) and a **Del** button. The rows carry the artist/album values in hidden fields so that the lists survive a re-render after a failed validation on *Save*.

### Deleting an artist or album
The **Del** buttons use the same pattern as the delete in the list of groups: the button (`type="button"`) opens a Bootstrap modal and carries `data-seido-modal-body` (the text, e.g. *"Freddie Mercury is about to be deleted."*) and `data-seido-selected-item-id` (the id). `select-list-items.js` copies the id into the hidden inputs `artistId` and `albumId` (both are filled, each handler reads only its own), and `modals.js` writes the text into the modal. There are two modals, `delArtistModal` and `delAlbumModal`, both inside the `<form>`; their **Ok** button has `asp-page-handler="DeleteArtist"` or `"DeleteAlbum"`.

The handlers `OnPostDeleteArtistAsync(Guid artistId)` and `OnPostDeleteAlbumAsync(Guid albumId)` delete **in the database at once** with `IArtistsService` / `IAlbumsService`, read the group again, replace `MusicGroupInput.Artists` and `Albums` with what is left (private `ReloadListsAsync`) and return `Page()`. There is no redirect, so unsaved edits of the group's name, genre and year stay in the form. `ModelState.Clear()` is not needed: the hidden inputs of the rows have an explicit `value="@Model.…"`, which wins over ModelState. **Undo** cannot bring a deleted item back. Deleting an id that no longer exists throws (HTTP 500).

### The handlers in detail

**`OnGetAsync(Guid? id)`** – shown in flow (1). `Guid?` makes the id optional (bound from the query string), which is what lets one page serve both *edit* and *create*: *New* in the list links to `/Members/EditGroup` (no id), *Edit* to `/Members/EditGroup?id=<guid>`. A new group has empty artist and album lists.

**`OnPostUndoAsync`** – re-reads the group from the database and rebuilds the InputModel. **`ModelState.Clear()`** is essential here: the tag helpers show the *posted* values (from ModelState) in preference to the model's values, so without clearing the page would still show the discarded edits. For the same reason the page writes explicit `value="@Model.…"` attributes on the hidden list inputs – an explicit attribute wins over ModelState.

#### Partial validation – `IsValidPartially`
The data annotations (`[Required]`, `[Range]`) are checked by the model binder for **the whole posted model, on every post**. `ModelState.IsValid` covers every bound property, not just the ones the pressed button cares about. `IsValidPartially(out result, keys)` (in `SeidoHelpers/SeidoHelpers.cs`) filters the ModelState errors to the **keys named by the handler** and returns their messages in `ModelValidationResult`. `OnPostSaveAsync` names the group's name, year and genre. The page lists the messages in red alert boxes (server-side fallback) and each input has an `asp-validation-for` span for client-side jQuery validation (`_ValidationScriptsPartial` in the `script` section).

Verified messages: *"You must provide a year between 1900 and 2026"* (the upper limit is the current year), *"You must provide a group name"*, *"You must select a music genre"*.

#### `OnPostSaveAsync`
```csharp
if (!ModelState.IsValidPartially(out validationResult, { Name, EstablishedYear, Genre })) { … return Page(); }

if (MusicGroupInput.StatusIM == StatusIM.Inserted)                          // create mode
{
    var newMg = await _mg_service.CreateMusicGroupAsync(MusicGroupInput.CreateCUdto());
    MusicGroupInput.MusicGroupId = newMg.Item.MusicGroupId;                 // the id is created by the database layer
}
var mg = (await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false)).Item;
mg = MusicGroupInput.UpdateModel(mg);       // the group's own fields
await _mg_service.UpdateMusicGroupAsync(new MusicGroupCUdto(mg));

return Inserted ? RedirectToPage("/ListOfGroups") : RedirectToPage("/ViewGroup", new { id = MusicGroupInput.MusicGroupId });
```
- Only the group's own fields are saved by Save. Artists and albums are deleted separately (see above), never created or updated.
- A successful Save ends with a redirect (Post/Redirect/Get): after *creating*, to the list; after *editing*, to the group's detail page. `RedirectToPage` builds the URLs, including the `id` query value.

### Known limitations
- **Year validation (minor caveat):** valid years run from 1900 up to the current year, implemented by the attribute `[YearUpToNow(1900)]` (in `SeidoHelpers/SeidoHelpers.cs`) on the group's `EstablishedYear`. Attribute arguments must be compile-time constants, so the attribute derives from `RangeAttribute` and passes `DateTime.Now.Year` to the base constructor; the error text is the template *"You must provide a year between {1} and {2}"*. Because it is still a `RangeAttribute`, the jQuery client-side validation works unchanged (the inputs get `data-val-range-min="1900"` and `data-val-range-max="2026"`). The upper limit is fixed when the attribute is first used, i.e. once per application start (a long-running site would pick up a new year at its next restart).
- **Created groups do not show up in the list:** a new group is saved as *unseeded* (`Seeded = false`), while the list only shows seeded groups (`UseSeeds = true`); it can be found by unchecking *Use seeded data* and searching, and is counted as "unseeded" in the data overview.
- **Unknown ids:** `ReadMusicGroupAsync` throws for an id that does not exist (HTTP 500).
- **No concurrency check and no authorization:** two users editing the same group overwrite each other (last Save wins), and anyone who can reach the page can edit – the `Members` folder is where authorization will be applied.
- The edit page has no *Cancel* link; leaving the page simply discards the in-memory changes. The file has an unused `using Newtonsoft.Json`.

### Trying it
1. Open **Famous groups** and click **Edit** on a row (or the pencil icon on a group's detail page).
2. Change the name, genre or year. The artists and albums are listed. Press **Del** on one, confirm with **Ok**, and it is deleted at once while your unsaved edits stay; **Edit** does nothing yet.
3. Press the **save** icon in the heading: you are returned to the group's detail page with the changes. Press the **undo** icon instead to discard the unsaved changes.
4. Press **New** in the list header to create a group: fill name, genre and year and press **save**.

---

## 2. Application structure (current)

```
AppRazor/
├── AppRazor.csproj               References Configuration, Encryptions, Models, Services; Nullable disabled
├── Program.cs                    DI registrations, HTTP pipeline, aliases /version /static /rock /queen
├── appsettings.json              Secrets, DatabaseConnections and DataService settings
├── app-seeds.json                Source data for SeedGenerator
├── Properties/launchSettings.json  Profiles http :5183, https :5001/:5000, IIS Express, AppMusicRazor
├── Pages/
│   ├── _ViewImports.cshtml       @using AppRazor, @namespace AppRazor.Pages, tag helpers
│   ├── _ViewStart.cshtml         Sets _Layout
│   ├── Index.cshtml (+ .cs)      Welcome page          -> /
│   ├── DataSourceInfo.cshtml (+ .cs)  Data overview    -> /DataSourceInfo
│   ├── ListOfGroups.cshtml (+ .cs)    Search, paged list, delete with modal, New/Edit buttons -> /ListOfGroups?pagenr=N&search=text
│   ├── ViewGroup.cshtml (+ .cs)       Group details    -> /ViewGroup?id=<guid>
│   ├── Members/
│   │   ├── Seed.cshtml (+ .cs)        Seed form        -> /Members/Seed
│   │   └── EditGroup.cshtml (+ .cs)   Edit / create a group (InputModels) -> /Members/EditGroup[?id=<guid>]
│   └── Shared/                   _Layout.cshtml, _LoginPartial.cshtml (empty placeholder), _ValidationScriptsPartial.cshtml
├── SeidoHelpers/SeidoHelpers.cs  IsValidPartially(...), PopulateSelectList<TEnum>()
└── wwwroot/                      index.html, css/ (incl. grid.css), js/seido/ (modals.js, select-list-items.js), favicon_io/, lib/ (Bootstrap, jQuery, jquery-validation)
```

### [Program.cs](AppRazor/Program.cs)
- **Services:** `AddRazorPages()`; `AddSecrets(env)` (user secrets or Azure Key Vault, chosen by `ApplicationSecrets:SecretStorage`); `AddEncryptions`; `AddDatabaseConnections`; `AddUserBasedDbContext`; `AddVersionInfo` and `AddEnvironmentInfo`; a named `HttpClient` "MusicWebApi"; scoped DbRepos and services (`IAdminService`→`AdminServiceDb`, `IMusicGroupsService`→`MusicGroupsServiceDb`, `IAlbumsService`→`AlbumsServiceDb`, `IArtistsService`→`ArtistsServiceDb`).
- **Pipeline:** `UseHsts` and `UseDeveloperExceptionPage` outside Development, `UseHttpsRedirection`, `UseStaticFiles`, `UseRouting`, `UseAuthentication`, `UseAuthorization`, `MapRazorPages()`; aliases `/version` (JSON with version info), `/static` (redirect to `/index.html`), `/rock` and `/queen` (redirects to filtered lists).

### [appsettings.json](AppRazor/appsettings.json) and launch settings
`ApplicationSecrets:SecretStorage`, `DatabaseConnections` (`DefaultDataUser`, `MigrationUser`, `UseDataSetWithTag`) and `DataService` (`DataSource`, `WebApiBaseUri`). Connection strings and credentials are kept in secrets. In `launchSettings.json` the `https` profile runs with `ASPNETCORE_ENVIRONMENT=Production` (and an extra `MyOwn` variable); `http`, `IIS Express` and `AppMusicRazor` run as Development.

### Layout, imports and footer
- `_ViewImports.cshtml` enables tag helpers (`asp-page`, `asp-page-handler`, `asp-route-*`, `asp-append-version`, the form tag helper with antiforgery token) in all pages and layouts, and lets pages refer to models without full namespaces.
- `_Layout.cshtml` is the common page frame (title *AppMusicRazor*): favicons, Bootstrap and extra CSS, an SVG icon sprite (including the *edit*, *undo* and *save* icons used on the edit page), header menu (*Home*, *Static*, *Data overview*, *Famous groups*, *Seed*), footer and the scripts (Bootstrap, jQuery, `modals.js`, `select-list-items.js`). The *Static* link is a plain `href="~/index.html"` since it points to a static file.
- The footer shows **Environment**, **Secret** (source and id) and **Data** (active data set tag and default data user), read from `IOptions<EnvironmentOptions>`. No credentials are displayed.

### List, search, delete and detail pages
- The list is read one page (10 groups) at a time (`pageNumber = pagenr`, `pageSize = 10`; the database applies `Skip/Take` and returns the total count too). Page numbers are zero-based in the URL and 1-based on screen. The search form posts `SearchFilter` and `UseSeeds` to `OnPostSearchAsync` (`[BindProperty]` on both properties); page links are GET links that carry `pagenr` and `search`.
- *Del* opens a confirmation modal and posts `OnPostDeleteGroupAsync`, which deletes and then redirects back to the same page of the (filtered) list.
- Each group name links to `ViewGroupModel.OnGetAsync(Guid id)` (`/ViewGroup?id=<guid>`), which shows the group with its artists and albums read-only.

### Data overview and Seed pages
- `DataSourceInfoModel.OnGetAsync()` calls `IAdminService.GuestInfoAsync()` and shows six counters (seeded/unseeded music groups, albums, artists) from the database view `gstusr.vwInfoDb`.
- `Pages/Members/Seed.cshtml` + `.cs` (`SeedModel`): `OnGetAsync()` loads `NrOfGroups`; `OnPostAsync()` validates the form, optionally removes all data, calls `SeedAsync(n)` (`SeedGenerator` + `app-seeds.json`) and redirects to the data overview.

---

## 3. Comparison with AppMvc and next steps

| | AppMvc | AppRazor |
|---|---|---|
| Edit page | `GroupController.EditGroup` + 8 POST actions, `ViewModels/EditGroup.cs`, `Views/Group/EditGroup.cshtml` | `Members/EditGroup.cshtml` + `EditGroupModel` with 9 handlers |
| InputModel classes | in `ViewModels/EditGroup.cs` | nested in the PageModel |
| How the form reaches the code | the view model is an **action parameter** (`Save(EditGroup vm)`) | `[BindProperty]` on `MusicGroupInput` and `PageHeader` |
| Button target | `asp-controller="Group" asp-action="Save"` → `/Group/Save` | `asp-page-handler="Save"` → `/Members/EditGroup?handler=Save` |
| Antiforgery | explicit `[ValidateAntiForgeryToken]` on every POST action | automatic for Razor Pages POST |
| Redirect after Save | `RedirectToAction("ListOfGroups")` / `("ViewGroup", new { id })` | `RedirectToPage("/ListOfGroups")` / `("/ViewGroup", new { id })` |
| Optional id | `EditGroup(Guid? id)` – route segment or query | `OnGetAsync(Guid? id)` – query string |
| URL | `/Group/EditGroup[/<guid>]` | `/Members/EditGroup[?id=<guid>]` |

Next: authentication and authorization with the prepared pipeline – creating, editing and deleting should be restricted to authorised users (the `Members` folder is the natural unit) – and hardening the edit page (the limitations above).
