# Exercises: Delete artists and albums with a modal confirmation

In these exercises you make the **Del** buttons in the *Artists* and *Albums* lists of the edit page work. When the user presses **Del**, a **modal** asks for a confirmation. When the user presses **Ok** in the modal, the artist (or album) is deleted in the database and the page shows the lists again.

You will do it twice, with the same idea:
- **Exercise 1:** `AppRazor`, page `Members/EditGroup`.
- **Exercise 2:** `AppMvc`, view `Group/EditGroup`.

The pattern is not new. You used it in branch `11-del-list-item` to delete a music group in the list of groups. The first part of this document is to **study that pattern**. The edit page adds two new problems, which are explained in Part 0.

## Prerequisites
- You are on branch `12ex-edit-list-item`. The edit page lists the artists and albums of a group. The **Edit** and **Del** buttons in the lists are empty and do nothing. The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors).
- The database is running and has seeded data (use the **Seed** page if the list is empty).
- Run `AppRazor` with `dotnet run --launch-profile http` (`http://localhost:5183`) and `AppMvc` with `dotnet run --launch-profile http` (`http://localhost:5204`).

> **The deletes are real.** An artist or album that you delete is removed from the database at once, not when you press **Save**. Use the **Seed** page with *Clear before seeding* ticked to get the data back.

---

# Part 0: Study the pattern

Open the delete in the list of groups. It is in your branch, in `AppRazor/Pages/ListOfGroups.cshtml` and `.cshtml.cs`, and in `AppMvc/Views/Group/ListOfGroups.cshtml` and `GroupController.DeleteGroup`. To see exactly what branch 11 added, run:

```
git diff 10-list-search 11-del-list-item -- AppRazor AppMvc
```

Also read the two scripts that do the client-side work: `wwwroot/js/seido/select-list-items.js` and `wwwroot/js/seido/modals.js`.

## The five pieces

**1. The Del button.** It does not submit anything. It opens the modal, and it carries the data that the modal needs:

```razor
<button type="button" class="btn btn-danger btn-sm m-1"
        data-bs-toggle="modal" data-bs-target="#delModal"
        data-seido-modal-body="@item.Name is about to be deleted."
        data-seido-selected-item-id="@item.MusicGroupId">
    Del
</button>
```

| Attribute | Used by | Meaning |
|---|---|---|
| `type="button"` | the browser | The button does **not** submit the form. |
| `data-bs-toggle="modal"` `data-bs-target="#delModal"` | Bootstrap | Open the modal with the id `delModal`. |
| `data-seido-modal-body` | `modals.js` | The text that is put in the body of the modal. |
| `data-seido-selected-item-id` | `select-list-items.js` | The id of the row that was clicked. |

**2. A hidden input that receives the id.** One input in the page, marked as a target:

```razor
<input type="hidden" name="groupId" data-seido-selected-item-id-target />
```

When a button with `data-seido-selected-item-id` is clicked, `select-list-items.js` copies the id into **every** input marked `data-seido-selected-item-id-target`. The `name` of the input is the name of the parameter that the handler will receive.

**3. The modal, inside the `<form>`.** It is plain Bootstrap markup:

```razor
<div class="modal fade" id="delModal" tabindex="-1" aria-labelledby="softModalLabel" aria-hidden="true">
    <div class="modal-dialog">
        <div class="modal-content">
            <div class="modal-header">
                <h5 class="modal-title text-danger" id="softModalLabel">Confirm deletion</h5>
                <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
            </div>
            <div class="modal-body">Hello from modal</div>
            <div class="modal-footer">
                <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
                <button type="submit" asp-page-handler="DeleteGroup" class="btn btn-primary btn-danger">Ok</button>
            </div>
        </div>
    </div>
</div>
```

- `modals.js` listens to `show.bs.modal` on every `.modal.fade`. It reads `data-seido-modal-body` from the button that opened the modal and puts it in `.modal-body`. It finds the text elements by their CSS classes (`.modal-title`, `.modal-body`, `.btn-secondary`, `.btn-primary`), so those classes must be there. "Hello from modal" is only the text that is shown if the button has no `data-seido-modal-body`.
- **Ok** is `type="submit"`, so it posts the form. In Razor Pages `asp-page-handler="DeleteGroup"` selects the handler `OnPostDeleteGroupAsync`. In MVC the button has `asp-controller="Group" asp-action="DeleteGroup"`.
- **Cancel** only closes the modal (`data-bs-dismiss="modal"`). Nothing is posted.

**4. The handler.** It receives the id as a parameter that has the same name as the hidden input, deletes with the service, and redirects:

```csharp
public async Task<IActionResult> OnPostDeleteGroupAsync(Guid groupId, int pagenr)
{
    await _service.DeleteMusicGroupAsync(groupId);
    ...
    return RedirectToPage("/ListOfGroups", new { pagenr, search = SearchFilter });
}
```

**5. Antiforgery.** The `<form>` tag helper adds a token and ASP.NET checks it on every post. You do not write any code for this. In AppMvc the action has `[HttpPost]` and `[ValidateAntiForgeryToken]`.

## The sequence

```
click Del   ─► select-list-items.js copies the id into the hidden input(s)
            ─► Bootstrap opens the modal ─► modals.js writes the text in the modal body
click Ok    ─► the form is posted (the hidden input has the id) ─► handler deletes ─► the page is shown again
click Cancel ─► the modal closes, nothing is posted
```

## Check yourself

Answer these before you continue.

1. Why is the **Del** button `type="button"`?
2. Why must the modal be **inside** the `<form>` tag?
3. What decides which handler parameter the id goes to?

<details>
<summary>Answers</summary>

1. A button in a form is `type="submit"` by default. It would post the form at once, before the user has seen the modal.
2. The **Ok** button must post the form, including the hidden input that holds the id. A button outside the form cannot do that.
3. The `name` of the hidden input (`groupId`) must be the same as the name of the handler parameter (`Guid groupId`). The model binder matches them by name.
</details>

## What is different on the edit page

| | `ListOfGroups` | `EditGroup` |
|---|---|---|
| Lists | One | **Two** (*Artists* and *Albums*) |
| Hidden inputs | `groupId` | **Two:** `artistId` and `albumId`. `select-list-items.js` copies the id into **both** each time. That is harmless: each handler only reads its own parameter. |
| Modals | `delModal` | **Two** with **different ids**: `delArtistModal` and `delAlbumModal`. The `data-bs-target` of the **Del** button selects which one opens. |
| Row id | `item.MusicGroupId` | The rows are written with `@for (int k ...)`, so the id is `Model.MusicGroupInput.Artists[k].ArtistId`. |
| After the delete | Redirect to the list (`RedirectToPage`/`RedirectToAction`) | **Do not redirect.** See below. |
| Services | `IMusicGroupsService` | Also `IArtistsService` and `IAlbumsService` |

**Why no redirect?** The edit page is a form with *unsaved* edits: the user may have changed the name, genre or year of the group. A redirect starts a new GET request and these edits are lost. So the handler deletes in the database, **reads the artists and albums again**, and shows the same page. The group's own fields are left as they were posted.

**Immediate delete.** In the list of groups the delete happens at once, and so it does here. It is *not* postponed until the user presses **Save**, and **Undo** cannot bring a deleted artist or album back.

> Deleting an artist removes the artist itself. An artist can be a member of several groups, so it disappears from all of them.

---

# Exercise 1: AppRazor

Work in `AppRazor/Pages/Members/EditGroup.cshtml.cs` and `EditGroup.cshtml`.

## Step 1: The services

The page model only has `IMusicGroupsService` today. Add `IArtistsService` and `IAlbumsService`: two fields, and two parameters in the constructor. They are injected just like in the other pages.

## Step 2: The handlers

Add two handlers, with the same names as the ones that the modals will use:

- `OnPostDeleteArtistAsync(Guid artistId)`
- `OnPostDeleteAlbumAsync(Guid albumId)`

Each one deletes with `DeleteArtistAsync` / `DeleteAlbumAsync` and then shows the page again with `return Page();`. Before it returns, it must refresh the lists of `MusicGroupInput`:

1. Read the group again with `_mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false)`.
2. Replace `MusicGroupInput.Artists` and `MusicGroupInput.Albums` with new lists of `ArtistIM` / `AlbumIM`, created from the artists and albums of the group. (You already have constructors that take the database model.)

Put step 1 and 2 in a private method that both handlers call.

> **Do not touch** `MusicGroupInput.Name`, `Genre` and `EstablishedYear`. They contain what the user typed.

<details>
<summary>Solution: <code>AppRazor/Pages/Members/EditGroup.cshtml.cs</code></summary>

The fields and the constructor:

```csharp
//Just like for WebApi
readonly IMusicGroupsService _mg_service = null;
readonly IAlbumsService _alb_service = null;
readonly IArtistsService _art_service = null;
readonly ILogger<EditGroupModel> _logger = null;
```

```csharp
public EditGroupModel(IMusicGroupsService mg_service, IAlbumsService alb_service,
                      IArtistsService art_service, ILogger<EditGroupModel> logger)
{
    _mg_service = mg_service;
    _alb_service = alb_service;
    _art_service = art_service;
    _logger = logger;
}
```

The handlers, for example just before `OnPostUndoAsync`:

```csharp
public async Task<IActionResult> OnPostDeleteArtistAsync(Guid artistId)
{
    //Delete in the database
    await _art_service.DeleteArtistAsync(artistId);

    await ReloadListsAsync();
    return Page();
}

public async Task<IActionResult> OnPostDeleteAlbumAsync(Guid albumId)
{
    //Delete in the database
    await _alb_service.DeleteAlbumAsync(albumId);

    await ReloadListsAsync();
    return Page();
}
```

The helper:

```csharp
//Artists and albums are deleted in the database at once. Read them again so the page shows what is left.
//The other fields of MusicGroupInput (name, genre, year) are kept, they may have unsaved edits.
private async Task ReloadListsAsync()
{
    var mg = await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false);
    MusicGroupInput.Artists = mg.Item.Artists?.Select(a => new ArtistIM(a)).ToList() ?? new List<ArtistIM>();
    MusicGroupInput.Albums = mg.Item.Albums?.Select(a => new AlbumIM(a)).ToList() ?? new List<AlbumIM>();
}
```
</details>

## Step 3: The artists list

Open `EditGroup.cshtml`. In the *Artists* section:

1. Add the hidden input `artistId` with `data-seido-selected-item-id-target`.
2. Change the **Del** button in the rows: `type="button"`, open `#delArtistModal`, and set `data-seido-modal-body` (use the first and last name of the artist) and `data-seido-selected-item-id` (the id of the artist).
3. Add the modal `delArtistModal` **after** the `@for` loop, but still inside the `<form>`. **Ok** posts to the handler `DeleteArtist`.

Leave the **Edit** button alone. It is the subject of the next exercise.

<details>
<summary>Solution: the Artists section of <code>EditGroup.cshtml</code></summary>

```razor
<div class="row g-1">
    <h3 class="pb-2">Artists</h3>

    <!-- This is where the id of the selected artist will be stored -->
    <input type="hidden" name="artistId" data-seido-selected-item-id-target />

    <div class="row mb-2 text-center">
        <div class="col-md-10 themed-grid-head-col">Name</div>
        <div class="col-md-2 themed-grid-head-col"></div>
    </div>

    @for (int k = 0; k < Model.MusicGroupInput.Artists.Count; k++)
    {
        <div class="row mb-2 text-center">

            <!-- Hidden fields so the list is preserved by the Modelbinder -->
            <input asp-for="MusicGroupInput.Artists[k].ArtistId" value="@Model.MusicGroupInput.Artists[k].ArtistId" type="hidden" />
            <input asp-for="MusicGroupInput.Artists[k].FirstName" value="@Model.MusicGroupInput.Artists[k].FirstName" type="hidden" />
            <input asp-for="MusicGroupInput.Artists[k].LastName" value="@Model.MusicGroupInput.Artists[k].LastName" type="hidden" />

            <div class="col-md-10 themed-grid-col">@Model.MusicGroupInput.Artists[k].FirstName @Model.MusicGroupInput.Artists[k].LastName</div>
            <div class="col-md-2 themed-grid-col">
                <!-- Empty button, to be implemented in an exercise -->
                <button class="btn btn-secondary btn-sm m-1" type="button">Edit</button>

                <!-- Button to trigger modal confirmation, the modal is in the form tag below -->
                <button class="btn btn-danger btn-sm m-1" type="button"
                        data-bs-toggle="modal" data-bs-target="#delArtistModal"
                        data-seido-modal-body="@Model.MusicGroupInput.Artists[k].FirstName @Model.MusicGroupInput.Artists[k].LastName is about to be deleted."
                        data-seido-selected-item-id="@Model.MusicGroupInput.Artists[k].ArtistId">
                    Del
                </button>
            </div>
        </div>
    }

    <!-- Modal in the form tag -->
    <div class="modal fade" id="delArtistModal" tabindex="-1" aria-labelledby="delArtistModalLabel" aria-hidden="true">
        <div class="modal-dialog">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title text-danger" id="delArtistModalLabel">Confirm deletion</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                </div>
                <div class="modal-body">
                    Hello from modal
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
                    <button type="submit" asp-page-handler="DeleteArtist" class="btn btn-primary btn-danger">Ok</button>
                </div>
            </div>
        </div>
    </div>
</div>
```
</details>

## Step 4: The albums list

Do the same for the *Albums* section on your own: the hidden input `albumId`, the **Del** button, and the modal `delAlbumModal` that posts to the handler `DeleteAlbum`. Use the album name in the text of the modal.

<details>
<summary>Solution: the Albums section of <code>EditGroup.cshtml</code></summary>

```razor
<div class="row g-1">
    <h3 class="pb-2">Albums</h3>

    <!-- This is where the id of the selected album will be stored -->
    <input type="hidden" name="albumId" data-seido-selected-item-id-target />

    <div class="row mb-2 text-center">
        <div class="col-md-8 themed-grid-head-col">Name</div>
        <div class="col-md-2 themed-grid-head-col">Release Year</div>
        <div class="col-md-2 themed-grid-head-col"></div>
    </div>

    @for (int k = 0; k < Model.MusicGroupInput.Albums.Count; k++)
    {
        <div class="row mb-2 text-center">

            <!-- Hidden fields so the list is preserved by the Modelbinder -->
            <input asp-for="MusicGroupInput.Albums[k].AlbumId" value="@Model.MusicGroupInput.Albums[k].AlbumId" type="hidden" />
            <input asp-for="MusicGroupInput.Albums[k].AlbumName" value="@Model.MusicGroupInput.Albums[k].AlbumName" type="hidden" />
            <input asp-for="MusicGroupInput.Albums[k].ReleaseYear" value="@Model.MusicGroupInput.Albums[k].ReleaseYear" type="hidden" />

            <div class="col-md-8 themed-grid-col">@Model.MusicGroupInput.Albums[k].AlbumName</div>
            <div class="col-md-2 themed-grid-col">@Model.MusicGroupInput.Albums[k].ReleaseYear</div>
            <div class="col-md-2 themed-grid-col">
                <!-- Empty button, to be implemented in an exercise -->
                <button class="btn btn-secondary btn-sm m-1" type="button">Edit</button>

                <!-- Button to trigger modal confirmation, the modal is in the form tag below -->
                <button class="btn btn-danger btn-sm m-1" type="button"
                        data-bs-toggle="modal" data-bs-target="#delAlbumModal"
                        data-seido-modal-body="@Model.MusicGroupInput.Albums[k].AlbumName is about to be deleted."
                        data-seido-selected-item-id="@Model.MusicGroupInput.Albums[k].AlbumId">
                    Del
                </button>
            </div>
        </div>
    }

    <!-- Modal in the form tag -->
    <div class="modal fade" id="delAlbumModal" tabindex="-1" aria-labelledby="delAlbumModalLabel" aria-hidden="true">
        <div class="modal-dialog">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title text-danger" id="delAlbumModalLabel">Confirm deletion</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                </div>
                <div class="modal-body">
                    Hello from modal
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
                    <button type="submit" asp-page-handler="DeleteAlbum" class="btn btn-primary btn-danger">Ok</button>
                </div>
            </div>
        </div>
    </div>
</div>
```
</details>

## Step 5: Test

Build and run `AppRazor`. Use the checklist in **Test checklist** below.

## Step 6: Commit

```
git add -A
git commit -m "AppRazor: delete artists and albums with modal confirmation"
```

---

# Exercise 2: AppMvc

The idea is exactly the same. The differences are in how MVC finds the code to run.

| | AppRazor | AppMvc |
|---|---|---|
| Where the code is | Handlers in the page model `EditGroup.cshtml.cs` | Actions in `Controllers/GroupController.cs` |
| What **Ok** posts to | `asp-page-handler="DeleteArtist"` | `asp-controller="Group" asp-action="DeleteArtist"` |
| Method | `OnPostDeleteArtistAsync(Guid artistId)` | `DeleteArtist(Guid artistId, EditGroup vm)` with `[HttpPost]` and `[ValidateAntiForgeryToken]` |
| The input model | The property `MusicGroupInput` of the page model | `vm.MusicGroupInput`. The model binder creates `vm` from the form, because it is an action parameter. |
| Show the page again | `return Page();` | `return View("EditGroup", vm);` |

## Step 1: The controller

Work in `AppMvc/Controllers/GroupController.cs`.

1. Add `IAlbumsService` and `IArtistsService` to the controller (fields and constructor).
2. Add the actions `DeleteArtist(Guid artistId, EditGroup vm)` and `DeleteAlbum(Guid albumId, EditGroup vm)`. They delete, refresh the lists of `vm.MusicGroupInput` in a private helper `ReloadListsAsync(EditGroup vm)`, and return `View("EditGroup", vm)`.

<details>
<summary>Solution: <code>GroupController.cs</code></summary>

```csharp
//Just like for WebApi
readonly IMusicGroupsService _mg_service = null;
readonly IAlbumsService _alb_service = null;
readonly IArtistsService _art_service = null;
readonly ILogger<GroupController> _logger = null;

//Inject services just like in WebApi
public GroupController(IMusicGroupsService mg_service, IAlbumsService alb_service, IArtistsService art_service, ILogger<GroupController> logger)
{
    _mg_service = mg_service;
    _alb_service = alb_service;
    _art_service = art_service;
    _logger = logger;
}
```

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteArtist(Guid artistId, EditGroup vm)
{
    //Delete in the database
    await _art_service.DeleteArtistAsync(artistId);

    await ReloadListsAsync(vm);
    return View("EditGroup", vm);
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteAlbum(Guid albumId, EditGroup vm)
{
    //Delete in the database
    await _alb_service.DeleteAlbumAsync(albumId);

    await ReloadListsAsync(vm);
    return View("EditGroup", vm);
}
```

```csharp
//Artists and albums are deleted in the database at once. Read them again so the page shows what is left.
//The other fields of MusicGroupInput (name, genre, year) are kept, they may have unsaved edits.
private async Task ReloadListsAsync(EditGroup vm)
{
    var mg = await _mg_service.ReadMusicGroupAsync(vm.MusicGroupInput.MusicGroupId, false);
    vm.MusicGroupInput.Artists = mg.Item.Artists?.Select(a => new EditGroup.ArtistIM(a)).ToList() ?? new List<EditGroup.ArtistIM>();
    vm.MusicGroupInput.Albums = mg.Item.Albums?.Select(a => new EditGroup.AlbumIM(a)).ToList() ?? new List<EditGroup.AlbumIM>();
}
```
</details>

## Step 2: The view

In `AppMvc/Views/Group/EditGroup.cshtml`, make the same changes as in Exercise 1, steps 3 and 4. The only difference is the **Ok** button of each modal:

```razor
<button type="submit" asp-controller="Group" asp-action="DeleteArtist" class="btn btn-primary btn-danger">Ok</button>
```

and `asp-controller="Group" asp-action="DeleteAlbum"` for the album modal. The rest of the markup is identical to AppRazor's.

## Step 3: Test and commit

Use the checklist below on `AppMvc`, then commit.

---

# Test checklist

Run it for **both** applications.

1. Open **Famous groups** and click **Edit** on a group that has several artists and albums.
2. Change the **group name**, but do **not** save.
3. Press **Del** on an artist. The modal shows *"Firstname Lastname is about to be deleted."* (the right artist, not the first one in the list).
4. Press **Cancel**. The modal closes, and nothing has changed.
5. Press **Del** and then **Ok**. The artist is gone from the list, the other artists are still there, and **the group name still shows what you typed**.
6. Do the same with an album. Check that the *name* of the album in the modal is correct.
7. Press the **save** icon. The detail page shows your new name, and the deleted artist and album are not listed.
8. Open the edit page again, change the name, delete another artist and press **undo**. The name goes back to the saved value, and the artist that you deleted is **still gone**. (It was deleted in the database at once.)
9. Delete **all** artists of a group. The list is empty and the page still works.
10. Open the edit page for a **new** group (**New** in the list of groups). There are no rows, so there are no **Del** buttons.

Both applications must behave the same way.

---

# Things that can go wrong

| Symptom | Likely cause |
|---|---|
| Pressing **Del** posts the page at once, with no modal | The **Del** button does not have `type="button"`. |
| **Ok** does nothing, or the page reloads with the same list | The modal is outside the `<form>`, or the handler/action name in the **Ok** button is wrong. |
| The handler runs, but the id is empty (`00000000-...`) | The `name` of the hidden input is not the same as the name of the handler parameter. |
| The modal opens, but the artist modal and the album modal mix up | The two modals have the same `id`, or `data-bs-target` points to the wrong one. |
| The modal always says *"Hello from modal"* | `data-seido-modal-body` is missing on the **Del** button, or the modal does not have the classes `modal fade`. |
| The browser console shows `Cannot read properties of null` when the modal opens | The modal is missing one of the classes that `modals.js` looks for: `modal-title`, `modal-body`, `btn-secondary` (Cancel) or `btn-primary` (Ok). |
| After a delete, the deleted row is still shown | The lists of `MusicGroupInput` were not refreshed after the delete. |
| After a delete, the changes to the group name are lost | You used `RedirectToPage` / `RedirectToAction`. Show the page again instead. |
| After a delete, the hidden values or names of the rows are wrong | You removed `value="@Model…"` from the hidden inputs of the rows. Keep them. |
| HTTP 500 when you press **Ok** | The artist/album does not exist in the database any more (see *Extra* below). |

**About `ModelState`.** In `Undo` the page calls `ModelState.Clear()`, because the tag helpers show the *posted* value of an input before the value in the model. You do **not** need it here: the hidden inputs of the rows have an explicit `value="@Model.…"` attribute, which wins over `ModelState`, and the group's own fields are what the user posted. Calling `Clear()` would even be wrong: a field whose posted text could not be bound (text in the year field, for example) would then show the model's value `0` instead of the text the user typed.

---

# Done when

- [ ] In AppRazor and AppMvc, **Del** on an artist and on an album opens a modal with the right name.
- [ ] **Cancel** changes nothing.
- [ ] **Ok** deletes the item in the database and shows the lists again, without a redirect.
- [ ] Unsaved edits of the group's name, genre and year are still in the form after a delete.
- [ ] The **Edit** buttons are still empty.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors, and each application is committed.

---

# Extra (optional)

1. **A message.** Show a message at the top of the page after a delete, for example *"Artist Freddie Mercury was deleted"*. The page model/view model needs a property for the text, and the view needs to show it.
2. **An item that is already gone.** Open the same edit page in two browser tabs and delete the same artist in both. The second **Ok** gives HTTP 500, because `DeleteArtistAsync` throws `ArgumentException` for an id that does not exist. Catch it, reload the lists and show a message instead.
3. **Discussion: delete at Save.** Suppose the delete should *not* happen until the user presses **Save**, and **Undo** should bring the item back. Which new things does the page need? (Hint: a status flag on each item, a hidden input for it, rows that are hidden but kept in the list so the indexes stay `0, 1, 2…`, and `Save` that does the deletes.) What is the price of that design compared with this one?
