# Exercises: View the details of an artist

The list of artists is paginated. In these exercises you make each artist in the list **clickable**, so that a click opens a **details page** for that artist: first name, last name, birthday, and the **music groups** the artist plays in.

- **Exercise 1:** a Razor Page `ViewArtist` in AppRazor.
- **Exercise 2:** an action `ViewArtist` and a view in AppMvc.

## Prerequisites
- You have finished `7ex-exercises.md` and `8ex-exercises.md`: both apps have a **paginated** list of artists (`ListOfArtists`), reached from the menu item **Artists**.
- The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors), and the database is running with seeded data (use the **Seed** page if needed).
- Ports when you run with `dotnet run --launch-profile http`: AppMvc `http://localhost:5204`, AppRazor `http://localhost:5183`.

---

# Part 0: Understand the idea

## Two kinds of reads

| | The list | The details |
|---|---|---|
| Question | Which artists are there? | Everything about **this** artist |
| Service call | `ReadArtistsAsync(seeded, flat, filter, pageNumber, pageSize)` | `ReadArtistAsync(id, flat)` |
| Result | `ResponsePageDto<IArtist>` with `PageItems` and `DbItemsCount` | `ResponseItemDto<IArtist>` with `Item` |
| `flat` | `true`: no music groups, enough for a list | `false`: the artist **with** its music groups |

Open `DbRepos/ArtistsDbRepos.cs` and read `ReadArtistAsync`. With `flat: false` it does `Include(a => a.MusicGroupsDbM)`, so the artist's `MusicGroups` are filled in. With `flat: true` they are not. The details page shows the music groups, so it needs `flat: false`. If no artist has the given id, `ReadArtistAsync` throws an `ArgumentException`.

## How the id gets from the list to the details

1. **The list** makes the name a link, and puts the artist's id in the address: `/ViewArtist?id=<guid>`. This is the tag helper `asp-route-id`.
2. **The details page** has a method that takes a parameter with the same name, `Guid id`. ASP.NET binds the value from the address to it.
3. The method reads **one** artist with `ReadArtistAsync(id, false)` and shows it.

| | AppRazor | AppMvc |
|---|---|---|
| Link in the list | `asp-page="/ViewArtist" asp-route-id="@item.ArtistId"` | `asp-controller="Artist" asp-action="ViewArtist" asp-route-id="@item.ArtistId"` |
| Method that takes the id | `OnGetAsync(Guid id)` | `ViewArtist(Guid id)` |
| Result is held in | A property on the page model | A property on the view model `ViewArtist` |
| Address | `/ViewArtist?id=...` | `/Artist/ViewArtist/<guid>` (`id` is the third part of the default route) |

## What the details page looks like

The page is a form where the values cannot be edited (`readonly`). It has the same look as the page that views a music group:

```razor
<div class="col-sm-6">
    <label for="firstName" class="form-label">First name</label>
    <input type="text" class="form-control" id="firstName" value="@Model.Artist.FirstName" readonly>
</div>
```

Below the form comes a list of the artist's music groups, in the same grid style as the list pages (`themed-grid-head-col`, `themed-grid-col`).

---

# Exercise 1: AppRazor

## Step 1: The page model

Create `AppRazor/Pages/ViewArtist.cshtml.cs`:

1. Inject `IArtistsService` and `ILogger<ViewArtistModel>`.
2. Add a property `Artist` of the type `IArtist`.
3. Add `OnGetAsync(Guid id)`. It reads the artist with `ReadArtistAsync(id, false)`, stores `.Item` in `Artist`, and returns the page.

<details>
<summary>Solution: <code>AppRazor/Pages/ViewArtist.cshtml.cs</code></summary>

**File: `AppRazor/Pages/ViewArtist.cshtml.cs`**
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Models.Interfaces;
using Services;

namespace AppRazor.Pages
{
	public class ViewArtistModel : PageModel
    {
        //Just like for WebApi
        readonly IArtistsService _service = null;
        readonly ILogger<ViewArtistModel> _logger = null;

        public IArtist Artist { get; set; }

        public async Task<IActionResult> OnGetAsync(Guid id)
        {
            Artist = (await _service.ReadArtistAsync(id, false)).Item;

            return Page();
        }

        //Inject services just like in WebApi
        public ViewArtistModel(IArtistsService service, ILogger<ViewArtistModel> logger)
        {
            _service = service;
            _logger = logger;
        }
    }
}
```

</details>

## Step 2: The page

Create `AppRazor/Pages/ViewArtist.cshtml`. It starts with `@page` and `@model ViewArtistModel`. Show:

- A heading `View details of an artist`.
- Read-only fields for **First name**, **Last name** and **Birthday**. The birthday is nullable. Show it as `yyyy-MM-dd`, or an empty field when it has no value.
- A section **Music groups** with a header row (**Name**, **Genre**, **Established**) and one row for each music group in `Model.Artist.MusicGroups`.

<details>
<summary>Solution: <code>AppRazor/Pages/ViewArtist.cshtml</code></summary>

**File: `AppRazor/Pages/ViewArtist.cshtml`**
```razor
@page
@model ViewArtistModel
@{
    ViewData["Title"] = "View artist";
}

<!-- Page view-artist -->
<div class="container px-4 py-4" id="view-artist">
    <h2 class="pb-2 border-bottom">
        View details of an artist
    </h2>
    <form class="needs-validation" novalidate>
        <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
            <div class="col-md-7 col-lg-10">

                <div class="row g-3">
                    <div class="col-sm-6">
                        <label for="firstName" class="form-label">First name</label>
                        <input type="text" class="form-control" id="firstName" value="@Model.Artist.FirstName" readonly>
                    </div>

                    <div class="col-sm-6">
                        <label for="lastName" class="form-label">Last name</label>
                        <input type="text" class="form-control" id="lastName" value="@Model.Artist.LastName" readonly>
                    </div>

                    <div class="col-sm-6">
                        <label for="birthday" class="form-label">Birthday</label>
                        <input type="text" class="form-control" id="birthday" value="@Model.Artist.BirthDay?.ToString("yyyy-MM-dd")" readonly>
                    </div>
                </div>

                <div class="row g-1">
                    <h3 class="pb-2">Music groups</h3>

                    <div class="row mb-2 text-center">
                        <div class="col-md-6 themed-grid-head-col">Name</div>
                        <div class="col-md-3 themed-grid-head-col">Genre</div>
                        <div class="col-md-3 themed-grid-head-col">Established</div>
                    </div>
                    @foreach (var item in Model.Artist.MusicGroups)
                    {
                        <div class="row mb-2 text-center">
                            <div class="col-md-6 themed-grid-col">@item.Name</div>
                            <div class="col-md-3 themed-grid-col">@item.Genre</div>
                            <div class="col-md-3 themed-grid-col">@item.EstablishedYear</div>
                        </div>
                    }
                </div>

            </div>
        </div>
    </form>
</div>
```

</details>

## Step 3: Make the artists in the list clickable

Open `AppRazor/Pages/ListOfArtists.cshtml`. In the `foreach`, the name is shown in a cell:

```razor
<div class="col-md-8 themed-grid-col">
    @item.FirstName @item.LastName
</div>
```

Wrap the name in a link to the page `/ViewArtist`, with the artist's id as `asp-route-id`.

<details>
<summary>Solution</summary>

Replace the name cell with:

```razor
<div class="col-md-8 themed-grid-col">
    <a asp-page="/ViewArtist" asp-route-id="@item.ArtistId">
        @item.FirstName @item.LastName
    </a>
</div>
```

</details>

## Step 4: Test and commit

```bash
dotnet build GoodMusic.slnx
cd AppRazor && dotnet run --launch-profile http
```

| Check | Expected |
|---|---|
| Open **Artists** | The names are links |
| Click a name | The address is `/ViewArtist?id=...`, and the page shows first name, last name, birthday and the artist's music groups |
| An artist without a birthday | The **Birthday** field is empty |
| Go to page 3 of the list, click an artist, then use the browser's **back** button | You return to page 3 |
| Change the `id` in the address to a made-up one | An error page, since the artist does not exist |

```bash
git add AppRazor
git commit -m "Add ViewArtist page to AppRazor"
```

---

# Exercise 2: AppMvc

Do the same in AppMvc. The pattern is the same. Only the places differ (see the table in Part 0).

## Step 1: The view model

Create `AppMvc/ViewModels/ViewArtist.cs` with one property, `Artist` of the type `IArtist`.

<details>
<summary>Solution: <code>AppMvc/ViewModels/ViewArtist.cs</code></summary>

**File: `AppMvc/ViewModels/ViewArtist.cs`**
```csharp
using Models.Interfaces;

namespace AppMvc.ViewModels
{
	public class ViewArtist
    {
        public IArtist Artist { get; set; }
    }
}
```

</details>

## Step 2: The action

Open `AppMvc/Controllers/ArtistController.cs`. Add an action `ViewArtist(Guid id)` that reads the artist with `ReadArtistAsync(id, false)`, puts it in the view model, and returns `View(vm)`.

<details>
<summary>Solution: <code>AppMvc/Controllers/ArtistController.cs</code></summary>

**File: `AppMvc/Controllers/ArtistController.cs`**
```csharp
using Microsoft.AspNetCore.Mvc;
using AppMvc.ViewModels;
using Services;

namespace AppMvc.Controllers;

public class ArtistController : Controller
{
    readonly IArtistsService _art_service = null;
    readonly ILogger<ArtistController> _logger = null;

    //Inject services just like in WebApi
    public ArtistController(IArtistsService art_service, ILogger<ArtistController> logger)
    {
        _art_service = art_service;
        _logger = logger;
    }

    public async Task<IActionResult> ListOfArtists(int pagenr)
    {
        //Create the viewModel
        var vm = new ListOfArtists() { ThisPageNr = pagenr };

        //Use the Service
        var _resp = await _art_service.ReadArtistsAsync(vm.UseSeeds, true, null, vm.ThisPageNr, vm.PageSize);
        vm.Artists = _resp.PageItems;
        vm.NrOfArtists = _resp.DbItemsCount;

        //Pagination
        vm.UpdatePagination(_resp.DbItemsCount);

        //Render the View
        return View(vm);
    }

    public async Task<IActionResult> ViewArtist(Guid id)
    {
        //use the Service
        var art = await _art_service.ReadArtistAsync(id, false);

        //Create the viewModel
        var vm = new ViewArtist() { Artist = art.Item };

        //Render the View
        return View(vm);
    }
}
```

</details>

## Step 3: The view

Create `AppMvc/Views/Artist/ViewArtist.cshtml`. It has the same content as the Razor Page, except for the first lines: `@model ViewArtist` (the view model, found through `@using AppMvc.ViewModels` in `_ViewImports.cshtml`) and no `@page`.

<details>
<summary>Solution: <code>AppMvc/Views/Artist/ViewArtist.cshtml</code></summary>

**File: `AppMvc/Views/Artist/ViewArtist.cshtml`**
```razor
@model ViewArtist
@{
    ViewData["Title"] = "View artist";
}

<!-- Page view-artist -->
<div class="container px-4 py-4" id="view-artist">
    <h2 class="pb-2 border-bottom">
        View details of an artist
    </h2>
    <form class="needs-validation" novalidate>
        <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
            <div class="col-md-7 col-lg-10">

                <div class="row g-3">
                    <div class="col-sm-6">
                        <label for="firstName" class="form-label">First name</label>
                        <input type="text" class="form-control" id="firstName" value="@Model.Artist.FirstName" readonly>
                    </div>

                    <div class="col-sm-6">
                        <label for="lastName" class="form-label">Last name</label>
                        <input type="text" class="form-control" id="lastName" value="@Model.Artist.LastName" readonly>
                    </div>

                    <div class="col-sm-6">
                        <label for="birthday" class="form-label">Birthday</label>
                        <input type="text" class="form-control" id="birthday" value="@Model.Artist.BirthDay?.ToString("yyyy-MM-dd")" readonly>
                    </div>
                </div>

                <div class="row g-1">
                    <h3 class="pb-2">Music groups</h3>

                    <div class="row mb-2 text-center">
                        <div class="col-md-6 themed-grid-head-col">Name</div>
                        <div class="col-md-3 themed-grid-head-col">Genre</div>
                        <div class="col-md-3 themed-grid-head-col">Established</div>
                    </div>
                    @foreach (var item in Model.Artist.MusicGroups)
                    {
                        <div class="row mb-2 text-center">
                            <div class="col-md-6 themed-grid-col">@item.Name</div>
                            <div class="col-md-3 themed-grid-col">@item.Genre</div>
                            <div class="col-md-3 themed-grid-col">@item.EstablishedYear</div>
                        </div>
                    }
                </div>

            </div>
        </div>
    </form>
</div>
```

</details>

## Step 4: Make the artists in the list clickable

Open `AppMvc/Views/Artist/ListOfArtists.cshtml`. Wrap the name in the `foreach` in a link to the action `ViewArtist` in the controller `Artist`, with the artist's id as `asp-route-id`.

<details>
<summary>Solution</summary>

Replace the name cell with:

```razor
<div class="col-md-8 themed-grid-col">
    <a asp-controller="Artist" asp-action="ViewArtist" asp-route-id="@item.ArtistId">
        @item.FirstName @item.LastName
    </a>
</div>
```

</details>

## Step 5: Test and commit

```bash
dotnet build GoodMusic.slnx
cd AppMvc && dotnet run --launch-profile http
```

Run the same checks as for AppRazor. The address of a details page is `/Artist/ViewArtist/<guid>`.

```bash
git add AppMvc
git commit -m "Add ViewArtist view to AppMvc"
```

---

## Done when
- [ ] In both apps, the names in the paginated artist list are links.
- [ ] A click opens a details page with first name, last name, birthday and the artist's music groups.
- [ ] The details are read with **one** call to `ReadArtistAsync(id, false)`.
- [ ] The browser's back button returns to the page of the list that you came from.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors.
