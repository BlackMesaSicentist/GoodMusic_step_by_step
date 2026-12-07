# Exercise: A simple page to create and edit an artist

In this exercise you make the **Edit** buttons in the *Artists* list of the edit page work, and add a **New artist** button. Both open a **new page**, `Members/EditArtist`, where the user can **create** an artist or **edit** the properties of an artist (first name, last name and birthday).

The purpose is to show a **simpler pattern** to create and edit an element than the one used for the music group in `Members/EditGroup` (branch `12-edit-list-item`). You will first study what makes the music group page complicated, and then build the artist page without those complications.

This exercise is for `AppRazor` only.

## Prerequisites
- You are on branch `12ex-edit-list-item`. The edit page lists the artists and albums of a group. The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors).
- You have done `12ex-exercises-delete-artist-album.md`, or at least you know how the **Del** buttons in the lists work. You do not need it for this exercise, but the **Edit** button that you will change sits next to the **Del** button.
- The database is running and has seeded data (use the **Seed** page if the list is empty).
- Run `AppRazor` with `dotnet run --launch-profile http` (`http://localhost:5183`).

> **The saves are real.** An artist that you create or change is written to the database when you press **save**. Use the **Seed** page with *Clear before seeding* ticked to get the original data back.

---

# Part 0: Study the music group pattern

Open `AppRazor/Pages/Members/EditGroup.cshtml.cs` and `EditGroup.cshtml`. They create **and** edit a music group with the same page. It works, but it has a lot of moving parts. Find these six in the code:

| # | In `EditGroup` | Why it is there |
|---|---|---|
| 1 | `StatusIM` (`Inserted` / `Unchanged`) in a **hidden input** | The page must remember between GET and POST whether it is creating or editing. |
| 2 | `PageHeader` in a **hidden input** | The header text is decided in the GET and must survive the POST, because the page is shown again if validation fails. |
| 3 | `IsValidPartially(out ..., keys)` | The form also posts the **lists** of artists and albums (hidden inputs), and the page has several post handlers that share the form. Only the keys of the group's own fields (`Name`, `EstablishedYear`, `Genre`) are checked when saving. |
| 4 | Hidden inputs for **every** row of the lists | The model binder only gets what is in the form. The lists must be posted back, or they are empty when the page is shown again. |
| 5 | Create is done in **three steps**: `CreateMusicGroupAsync` → `ReadMusicGroupAsync` → `UpdateMusicGroupAsync` | The group is created, read back with its new id, and then updated with the posted values: two extra calls to the database. |
| 6 | A separate **Undo** handler with `ModelState.Clear()` | The tag helpers show the *posted* value before the value in the model, so `Clear()` is needed to show the reloaded values. |

All of this is needed for the group because its page edits a group **and** shows two lists. An artist has no lists on its own page. That is the opening for a simpler pattern.

## The simpler pattern

| | `EditGroup` (music group) | `EditArtist` (this exercise) |
|---|---|---|
| Create or edit? | `StatusIM` in a hidden input | **`artistId` in the query string**, received as the handler parameter `Guid? artistId`. No `artistId` means create. The handler sets `IsNew = !artistId.HasValue`. |
| Page header | `PageHeader` in a hidden input | Decided in the `.cshtml` from `Model.IsNew`. Nothing to remember in the form. |
| The group of the artist | Not needed | **`musicGroupId` in the query string**, received as the handler parameter `Guid musicGroupId`. Used when creating, and to go back to the group. |
| Input model | Properties **and** two lists | **Flat:** `FirstName`, `LastName`, `BirthDay`. |
| Hidden inputs | `MusicGroupId`, `StatusIM`, `PageHeader` and three for every row | **None.** |
| Validation | `IsValidPartially(keys)` | **`ModelState.IsValid`** |
| Create | create → read → update | **One call:** `CreateArtistAsync`, with the music group id in `MusicGroupsId`. |
| Undo | Handler + `ModelState.Clear()` | **A link** back to `EditGroup`. Nothing has been saved, so there is nothing to undo. |
| Post handler | Named: `OnPostSaveAsync` | **Unnamed:** `OnPostAsync`. There is only one. |

The idea: **put the state in the URL, not in hidden inputs.** The URL says what you are working with:

```
/Members/EditArtist?musicGroupId=<guid>                   ← create a new artist in that group
/Members/EditArtist?musicGroupId=<guid>&artistId=<guid>   ← edit that artist
```

The page posts to the **same URL**, so the same two values are available in the POST. Both `OnGetAsync` and `OnPostAsync` take them as **handler parameters** with the same names, and the model binder fills them from the query string, with no hidden inputs. Compare with the **Del** pattern in `11-del-list-item`, which carried the id in a hidden input because it had to *change* when a button was clicked. Here the id does not change while the page is open.

## Two things to know before you start

**1. Handler parameters.** The parameters of a handler method are bound by **name**, from the route, the query string and the form, in both GET and POST. `OnGetAsync(Guid musicGroupId, Guid? artistId)` therefore gets the values of `?musicGroupId=...&artistId=...`. A parameter that is not in the request gets its default (`Guid.Empty` and `null`). The values only live during that one request. The page needs them when it is rendered, so the handler copies them to two plain properties of the page model: `MusicGroupId` and `IsNew`.

**2. A form posts to its own URL, including the query string.** This is the browser's behaviour when `<form method="post">` has no `action`. But watch out for `asp-page-handler`. The button

```razor
<button type="submit" asp-page-handler="Save">
```

is rendered as `formaction="/Members/EditArtist?handler=Save"`. That **replaces** the url of the form, and the query string (`musicGroupId`, `artistId`) is lost. This is why the artist page has **one unnamed post handler** (`OnPostAsync`) and the save button has **no** `asp-page-handler`.

## Check yourself

Answer these before you continue.

1. Why does `EditGroup` need `StatusIM` in a hidden input, and why does `EditArtist` not?
2. In `OnPostAsync(Guid musicGroupId, Guid? artistId)` the parameters have no value in the form, only in the query string. Why do they still get their values?
3. A user opens `/Members/EditArtist?musicGroupId=...&artistId=...`, changes the first name and presses **save**. Which URL does the browser post to?

<details>
<summary>Answers</summary>

1. After the POST the page does not know any more if it was a create or an edit, unless the GET stored it in the form. In `EditArtist` the answer is in the URL (`artistId` is there or not), and the POST goes to the same URL.
2. Handler parameters are bound from **all** the sources: route, query string and form. The form posts to the same URL as the page, so the query string is part of the POST. If you rename a parameter, for example to `groupId`, it no longer matches `musicGroupId` and gets the default value: `OnGetAsync` would return *400 Bad Request*.
3. To the same URL, including `?musicGroupId=...&artistId=...`, because the form has no `action` and the button has no `asp-page-handler`.
</details>

---

# The exercise

Work in `AppRazor/Pages/Members/`. You create two new files, `EditArtist.cshtml.cs` and `EditArtist.cshtml`, and you change `EditGroup.cshtml`.

## Step 1: The page model and its services

Create `EditArtist.cshtml.cs`. The page model:

- is called `EditArtistModel`, in the namespace `AppRazor.Pages`, and derives from `PageModel`,
- gets `IArtistsService` and `ILogger<EditArtistModel>` injected, just like `EditGroupModel` does,
- has the two plain properties `Guid MusicGroupId` and `bool IsNew`. They are set by the handlers and read by the page,
- has `[BindProperty] public ArtistIM ArtistInput { get; set; }`.

Leave the handlers for the next steps.

<details>
<summary>Solution: the page model so far</summary>

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Services;
using Models.DTO;
using Models.Interfaces;

namespace AppRazor.Pages
{
    public class EditArtistModel : PageModel
    {
        //Just like for WebApi
        readonly IArtistsService _art_service = null;
        readonly ILogger<EditArtistModel> _logger = null;

        //Set by the handlers from the query string, so the page can use them
        public Guid MusicGroupId { get; set; }
        public bool IsNew { get; set; }

        //InputModel (IM) contains ONLY the properties that are bound to the <form> tag
        [BindProperty]
        public ArtistIM ArtistInput { get; set; }

        #region Constructors
        //Inject services just like in WebApi
        public EditArtistModel(IArtistsService art_service, ILogger<EditArtistModel> logger)
        {
            _art_service = art_service;
            _logger = logger;
        }
        #endregion
    }
}
```
</details>

## Step 2: The input model

Add the class `ArtistIM` inside `EditArtistModel`. It has **only** the three properties that the user edits:

| Property | Validation |
|---|---|
| `FirstName` | `[Required]` with a message |
| `LastName` | `[Required]` with a message |
| `DateTime? BirthDay` | none, it is optional. Add `[DataType(DataType.Date)]`. |

Give it three members, like `MusicGroupIM` has:

- an empty constructor,
- a constructor that takes an `IArtist` and copies the three properties,
- `IArtist UpdateModel(IArtist model)` that copies the three properties **to** the model and returns it,
- `ArtistCUdto CreateCUdto(Guid musicGroupId)` that returns a new `ArtistCUdto` with `ArtistId = null`, the three properties, and `MusicGroupsId = new List<Guid> { musicGroupId }`.

> **Why `MusicGroupsId`?** The artist is created as a member of the group, with one call. `CreateArtistAsync` in `ArtistsDbRepos` loops over `MusicGroupsId` to connect the artist to its groups. Its default value is `null`, so if you forget to set it, the create fails with a `NullReferenceException`.

<details>
<summary>Solution: <code>ArtistIM</code></summary>

```csharp
#region Input Model
public class ArtistIM
{
    [Required(ErrorMessage = "You must provide a first name")]
    public string FirstName { get; set; }

    [Required(ErrorMessage = "You must provide a last name")]
    public string LastName { get; set; }

    //Optional
    [DataType(DataType.Date)]
    public DateTime? BirthDay { get; set; }

    public ArtistIM() { }
    public ArtistIM(IArtist model)
    {
        FirstName = model.FirstName;
        LastName = model.LastName;
        BirthDay = model.BirthDay;
    }

    //to update the model in database
    public IArtist UpdateModel(IArtist model)
    {
        model.FirstName = this.FirstName;
        model.LastName = this.LastName;
        model.BirthDay = this.BirthDay;
        return model;
    }

    //to create a new artist in the database, as a member of the music group
    public ArtistCUdto CreateCUdto(Guid musicGroupId) => new()
    {
        ArtistId = null,
        FirstName = this.FirstName,
        LastName = this.LastName,
        BirthDay = this.BirthDay,
        MusicGroupsId = new List<Guid> { musicGroupId }
    };
}
#endregion
```
</details>

## Step 3: The GET handler

Add `OnGetAsync(Guid musicGroupId, Guid? artistId)`. The parameters are bound from the query string by name.

1. If `musicGroupId` is `Guid.Empty`, return `BadRequest("musicGroupId is required")`. Without a group the page has nowhere to go back to.
2. Copy to the page model, so the page can use them: `MusicGroupId = musicGroupId;` and `IsNew = !artistId.HasValue;`.
3. If `IsNew`, set `ArtistInput` to `new ArtistIM()`.
4. Otherwise read the artist with `_art_service.ReadArtistAsync(artistId.Value, false)` and set `ArtistInput = new ArtistIM(artist.Item)`.
5. `return Page();`

<details>
<summary>Solution: <code>OnGetAsync</code></summary>

```csharp
#region HTTP Requests
//The handler parameters are bound from the query string, for example /Members/EditArtist?musicGroupId=...&artistId=...
//No artistId in the query string means that we create a new artist
public async Task<IActionResult> OnGetAsync(Guid musicGroupId, Guid? artistId)
{
    if (musicGroupId == Guid.Empty) return BadRequest("musicGroupId is required");

    MusicGroupId = musicGroupId;
    IsNew = !artistId.HasValue;

    if (IsNew)
    {
        ArtistInput = new ArtistIM();
    }
    else
    {
        var artist = await _art_service.ReadArtistAsync(artistId.Value, false);
        ArtistInput = new ArtistIM(artist.Item);
    }

    return Page();
}
#endregion
```
</details>

## Step 4: The POST handler

Add `OnPostAsync(Guid musicGroupId, Guid? artistId)`. Notice the name: no `Save`. It is the only post handler of the page. It has the same two parameters as the GET handler, and they are bound from the query string of the URL that the form posts to.

1. The same `musicGroupId` check, and the same two assignments to `MusicGroupId` and `IsNew`, as in the GET. They are needed here too: if the page is shown again because of an error, it uses them.
2. Server side validation of the birthday. Add an error to `ModelState` if `ArtistInput.BirthDay` is after `DateTime.Today` (use the key `"ArtistInput.BirthDay"`).
3. If `!ModelState.IsValid`, `return Page();`. Not a redirect: the page must show the errors and keep what the user typed.
4. If `IsNew`, create: `_art_service.CreateArtistAsync(ArtistInput.CreateCUdto(MusicGroupId))`.
5. Otherwise update: read the artist with `ReadArtistAsync(artistId.Value, false)`, call `ArtistInput.UpdateModel(artist)`, and send `new ArtistCUdto(artist)` to `UpdateArtistAsync`.
6. `return RedirectToPage("/Members/EditGroup", new { id = musicGroupId });`

> **Why `flat: false` when reading for an update?** `new ArtistCUdto(artist)` copies the ids of the artist's music groups to `MusicGroupsId`, and `UpdateArtistAsync` **replaces** the groups of the artist with that list. With a flat read the groups are missing and the artist would be removed from all its groups. Always read the full model before an update.

> **Why redirect?** After a successful save the work is done. The redirect (post/redirect/get) also means that pressing *refresh* does not post the form a second time, which would create the artist twice.

<details>
<summary>Solution: <code>OnPostAsync</code></summary>

```csharp
//The only post handler, so it needs no name and the save button needs no asp-page-handler.
//The form has no action, so it posts to the same url and the query string follows along.
public async Task<IActionResult> OnPostAsync(Guid musicGroupId, Guid? artistId)
{
    if (musicGroupId == Guid.Empty) return BadRequest("musicGroupId is required");

    MusicGroupId = musicGroupId;
    IsNew = !artistId.HasValue;

    if (ArtistInput.BirthDay > DateTime.Today)
    {
        ModelState.AddModelError("ArtistInput.BirthDay", "The birthday cannot be in the future");
    }

    if (!ModelState.IsValid)
    {
        return Page();
    }

    if (IsNew)
    {
        await _art_service.CreateArtistAsync(ArtistInput.CreateCUdto(MusicGroupId));
    }
    else
    {
        //Read the artist so it can be updated, non-flat to keep its music groups
        var artist = (await _art_service.ReadArtistAsync(artistId.Value, false)).Item;

        artist = ArtistInput.UpdateModel(artist);
        await _art_service.UpdateArtistAsync(new ArtistCUdto(artist));
    }

    return RedirectToPage("/Members/EditGroup", new { id = musicGroupId });
}
```

Place it in the same `#region HTTP Requests`, after `OnGetAsync`.
</details>

## Step 5: The Razor page

Create `EditArtist.cshtml`. Copy the structure of `EditGroup.cshtml` (`container`, `<form class="needs-validation" method="post" novalidate>`, the `<h2>` with the icons, the `@section script`) and change:

1. `@model EditArtistModel`.
2. The header is decided here, with `Model.IsNew`: *"Create a new artist"* or *"Edit details of an artist"*.
3. The **save** button is a plain `type="submit"`, **without** `asp-page-handler`.
4. The **undo** icon is a link: `<a asp-page="/Members/EditGroup" asp-route-id="@Model.MusicGroupId">`. It leaves the page and nothing is saved.
5. Three inputs, with `asp-for`: `ArtistInput.FirstName` and `ArtistInput.LastName` (`type="text"`) and `ArtistInput.BirthDay` (`type="date"`). Each with an `asp-validation-for` span.
6. The block for server side errors, copied from `EditGroup.cshtml`, but based on `ModelState` instead of `Model.ValidationResult`.
7. **No hidden inputs.**

<details>
<summary>Solution: <code>AppRazor/Pages/Members/EditArtist.cshtml</code></summary>

```razor
@page
@model EditArtistModel
@{
    ViewData["Title"] = "Edit artist";
}
<!-- Page edit-artist -->
<div class="container px-4 py-4" id="edit-artist">
    <form class="needs-validation" method="post" novalidate>
        <h2 class="pb-2 border-bottom">
            @(Model.IsNew ? "Create a new artist" : "Edit details of an artist")
            <button class="btn btn-primary-outline" type="submit">
                <svg class="bi text-body-secondary flex-shrink-0 me-3" width="1.75em" height="1.75em"><use xlink:href="#save" /></svg>
            </button>
            <a asp-page="/Members/EditGroup" asp-route-id="@Model.MusicGroupId">
                <svg class="bi text-body-secondary flex-shrink-0 me-3" width="1.75em" height="1.75em"><use xlink:href="#undo" /></svg>
            </a>
        </h2>

        <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
            <div class="col-md-7 col-lg-10">

                <!-- Server side validation errors, rough but just in case client side validation is not working or tampered with -->
                @if (!ModelState.IsValid)
                {
                    <div class="row g-3">
                        @foreach (var item in ModelState.Values.SelectMany(v => v.Errors))
                        {
                            <span class="alert alert-danger" role="alert">
                                @item.ErrorMessage
                            </span>
                        }
                    </div>
                }

                <div class="row g-3">
                    <div class="col-sm-6">
                        <label for="firstName" class="form-label">First name</label>
                        <input type="text" class="form-control" id="firstName" asp-for="ArtistInput.FirstName">
                        <span asp-validation-for="ArtistInput.FirstName" class="invalid-feedback"></span>
                    </div>

                    <div class="col-sm-6">
                        <label for="lastName" class="form-label">Last name</label>
                        <input type="text" class="form-control" id="lastName" asp-for="ArtistInput.LastName">
                        <span asp-validation-for="ArtistInput.LastName" class="invalid-feedback"></span>
                    </div>

                    <div class="col-sm-6">
                        <label for="birthDay" class="form-label">Birthday (optional)</label>
                        <input type="date" class="form-control" id="birthDay" asp-for="ArtistInput.BirthDay">
                        <span asp-validation-for="ArtistInput.BirthDay" class="invalid-feedback"></span>
                    </div>
                </div>

            </div>
        </div>
    </form>
</div>

@section script
{
    <partial name="_ValidationScriptsPartial" />
}
```
</details>

## Step 6: Link to the page from `EditGroup`

In `EditGroup.cshtml`, in the *Artists* section:

1. Replace the empty **Edit** `<button>` in the rows with a link that looks the same (`class="btn btn-secondary btn-sm m-1"`). It goes to `/Members/EditArtist` with **two** route values: `musicGroupId` and `artistId`.
2. Add a **New artist** link in the header of the section. It goes to the same page with **only** `musicGroupId`.
3. Show **New artist** only if the group is saved, i.e. `Model.MusicGroupInput.MusicGroupId != Guid.Empty`. A group that you are just creating has no id to pass.

Use `asp-page` and `asp-route-...`, so the tag helper builds the query string for you. Do **not** build the URL by hand.

<details>
<summary>Solution: the Artists section of <code>EditGroup.cshtml</code></summary>

The header:

```razor
<h3 class="pb-2">
    Artists
    @if (Model.MusicGroupInput.MusicGroupId != Guid.Empty)
    {
        <!-- A new group is not saved yet, so there is no MusicGroupId to pass -->
        <a class="btn btn-secondary btn-sm m-1" asp-page="/Members/EditArtist"
           asp-route-musicGroupId="@Model.MusicGroupInput.MusicGroupId">New artist</a>
    }
</h3>
```

The **Edit** link in the rows, instead of the empty button:

```razor
<a class="btn btn-secondary btn-sm m-1" asp-page="/Members/EditArtist"
   asp-route-musicGroupId="@Model.MusicGroupInput.MusicGroupId"
   asp-route-artistId="@Model.MusicGroupInput.Artists[k].ArtistId">Edit</a>
```

The links render as, for example:

```
/Members/EditArtist?musicGroupId=c856e546-...
/Members/EditArtist?musicGroupId=c856e546-...&artistId=821d8f8e-...
```
</details>

> **Unsaved edits are lost.** An `<a>` link is a plain GET to another page. If the user has changed the name of the group in `EditGroup` and presses **Edit** or **New artist**, those changes are not saved. That is acceptable here: it is the price of the simple pattern, and the user presses **save** on the group before going to an artist. (In the delete exercise the page *stayed* on `EditGroup`, which is why it needed to protect the unsaved edits.)

## Step 7: Test

Build and run `AppRazor`. Use the checklist in **Test checklist** below.

## Step 8: Commit

```
git add -A
git commit -m "AppRazor: EditArtist page to create and edit an artist"
```

---

# Test checklist

1. Open **Famous groups**, press **Edit** on a group, and look at the url of the **Edit** link of an artist (hover, or *Inspect*). It has both `musicGroupId` and `artistId`.
2. Press **New artist**. The header says *"Create a new artist"*, the fields are empty, and the url has only `musicGroupId`.
3. Press **save** with empty fields. The page stays, the first and last name show an error, and the url is unchanged.
4. Enter a first name, a last name and a birthday in the future. You get the error *"The birthday cannot be in the future"*, and what you typed is still in the fields.
5. Enter a valid first name, last name and **no** birthday. After **save** you are back on the edit page of the **same group**, and the new artist is in the list.
6. Press **Edit** on the new artist. The header says *"Edit details of an artist"* and the fields have the saved values. Change the last name, add a birthday, press **save**. The list shows the new name.
7. Press **Edit** on the same artist again. The birthday you saved is shown in the date field.
8. Press **Edit**, change something, and press the **undo** icon. You are back on the edit page, and nothing is changed.
9. Open the group in **View** (the detail page). The artist is listed there too.
10. Open `/Members/EditArtist` **without** a query string. You get *400 Bad Request*.
11. Open the edit page of a **new** group (**New** in the list of groups). There is **no** *New artist* link.
12. Edit an artist that is a member of **two** groups (the seed picks artists from a shared pool, so some belong to several groups: look through the groups until you find one). Save it. The artist is **still a member of both** groups.

---

# Things that can go wrong

| Symptom | Likely cause |
|---|---|
| After **save** you get *400 Bad Request* (`musicGroupId is required`), but the page opened fine | The save button has `asp-page-handler="Save"`. It renders a `formaction` **without the query string**. Remove `asp-page-handler` and name the handler `OnPostAsync`. |
| **Edit** opens the page empty with the header *"Create a new artist"* | The link has no `asp-route-artistId`, or the name of the handler parameter is not exactly `artistId`. |
| Every **Edit** opens the page, but with *400 Bad Request* | The link has no `asp-route-musicGroupId`, or the name of the handler parameter is not exactly `musicGroupId`. |
| `NullReferenceException` when you create an artist | `MusicGroupsId` is not set in `CreateCUdto`. Its default is `null`. |
| After editing, the artist has disappeared from its group | The artist was read with `flat: true` before the update, so `MusicGroupsId` was empty. |
| `ArtistId must be null when creating a new object` | `CreateCUdto` copies an id. It must set `ArtistId = null`. |
| An artist is created twice after pressing *refresh* | The POST handler returns `Page()` after a successful save instead of `RedirectToPage`. |
| The birthday field is empty when you edit an artist that has one | The input is `type="text"`. Use `type="date"`, which expects the format `yyyy-MM-dd` (the tag helper writes it for you). |
| Errors from `ModelState.AddModelError` are not shown | The block with `@if (!ModelState.IsValid)` is missing. The `invalid-feedback` span is only visible when the **client side** script has marked the input as invalid. |
| The saved artist always has empty names | The input `name` does not start with `ArtistInput.`. Use `asp-for="ArtistInput.…"`. |

---

# Done when

- [ ] **New artist** and **Edit** in `EditGroup` open `Members/EditArtist`, with the group id (and the artist id for **Edit**) in the **query string**.
- [ ] A new artist is created as a member of the group, and the page returns to the edit page of that group.
- [ ] An existing artist can be changed (first name, last name, birthday) and is still a member of all its groups.
- [ ] Missing names and a birthday in the future give an error, and the user's input is kept.
- [ ] The undo icon returns to the group without saving.
- [ ] `EditArtist` has **no** hidden inputs, no `StatusIM`, no `PageHeader`, and only one post handler, `OnPostAsync`.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors, and the work is committed.

