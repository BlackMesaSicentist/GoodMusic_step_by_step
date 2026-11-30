# Exercises: List the artists

The page **Famous groups** (`ListOfGroups`) lists the music groups from the database. In these exercises you build the same kind of page for the **artists**:

- **Exercise 1:** a Razor Page `ListOfArtists` in AppRazor.
- **Exercise 2:** a controller action, a view model and a view `ListOfArtists` in AppMvc.

Both get a menu item **Artists**.

## Prerequisites
- You are on branch `7ex-data-list`. The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors).
- The database is running and has seeded data. Use the **Seed** page if the lists are empty.
- Ports when you run with `dotnet run --launch-profile http`: AppMvc `http://localhost:5204`, AppRazor `http://localhost:5183`.

---

# Part 0: Study the pattern in `ListOfGroups`

Run both applications and open **Famous groups**. Then read the code. Both apps use the same three-part pattern.

## AppRazor: `Pages/ListOfGroups.cshtml.cs` and `Pages/ListOfGroups.cshtml`

| Part | Code |
|---|---|
| The service is injected | The constructor takes `IMusicGroupsService service` (already registered in `Program.cs`) |
| Data held by the page model | `UseSeeds` (`true`), `MusicGroups` (a `List<IMusicGroup>`), `NrOfGroups` |
| Reading, in `OnGetAsync` | Read **one** group to get `DbItemsCount`, then read **all** groups with `DbItemsCount` as the page size |
| Rendering | `@page`, `@model ListOfGroupsModel`, a `foreach` over `Model.MusicGroups` |

## AppMvc: `Controllers/GroupController.cs`, `ViewModels/ListOfGroups.cs` and `Views/Group/ListOfGroups.cshtml`

| Part | Code |
|---|---|
| The service is injected | The controller's constructor takes `IMusicGroupsService` (already registered) |
| Data held | The view model `ListOfGroups` has `UseSeeds`, `MusicGroups` and `NrOfGroups` |
| Reading | The action `ListOfGroups()` creates the view model, does the same two reads, fills the view model, and returns `View(vm)` |
| Rendering | `@model ListOfGroups`, a `foreach` over `Model.MusicGroups` |

## The pattern, in code

```csharp
//Read one group to get the total count of groups in the database
var _resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, null, 0, 1);
MusicGroups = _resp.PageItems;
NrOfGroups = _resp.DbItemsCount;

//Read all groups from the database
_resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, null, 0, NrOfGroups);
MusicGroups = _resp.PageItems;
NrOfGroups = _resp.DbItemsCount;
```

Notice:
- `MusicGroups is not null` is checked in the page, because the list is `null` until it has been read.
- The page header row and the item rows use the Bootstrap grid (`row`, `col-md-12`, `themed-grid-head-col`, `themed-grid-col`).
- The page is reached from a menu item in `_Layout.cshtml`.

## The service for artists

`IArtistsService` is built exactly like `IMusicGroupsService`, and it is registered in both `Program.cs` files:

```csharp
Task<ResponsePageDto<IArtist>> ReadArtistsAsync(bool seeded, bool flat, string filter, int pageNumber, int pageSize);
```

An `IArtist` has `ArtistId`, `FirstName`, `LastName` and `BirthDay` (a `DateTime?`, so it can be empty). `flat: true` reads the artists without their music groups, which is enough here.

**In this exercise, replace "music group" with "artist" everywhere in the pattern.**

---

# Exercise 1: AppRazor, the page `ListOfArtists`

The page lists the artists with **Name** (first name and last name) and **Birthday**.

## Step 1: The page model

Create `AppRazor/Pages/ListOfArtists.cshtml.cs`. Model it on `ListOfGroups.cshtml.cs`:

1. Inject `IArtistsService` and `ILogger<ListOfArtistsModel>`.
2. Hold `UseSeeds` (`true`), the list `Artists` (`List<IArtist>`) and `NrOfArtists`.
3. In `OnGetAsync`, read one artist to get `DbItemsCount`, then read all artists. Use `flat: true`.

`IArtist` is in the namespace `Models.Interfaces`.

<details>
<summary>Solution: <code>AppRazor/Pages/ListOfArtists.cshtml.cs</code></summary>

**File: `AppRazor/Pages/ListOfArtists.cshtml.cs`**
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Models.Interfaces;
using Services;

namespace AppRazor.Pages
{
    public class ListOfArtistsModel : PageModel
    {
        readonly IArtistsService _service = null;
        readonly ILogger<ListOfArtistsModel> _logger = null;

        public bool UseSeeds { get; set; } = true;

        public List<IArtist> Artists { get; set; }

        public int NrOfArtists { get; set; }

        //will execute on a Get request
        public async Task<IActionResult> OnGetAsync()
        {
            //Read one artist to get the total count of artists in the database
            var _resp = await _service.ReadArtistsAsync(UseSeeds, true, null, 0, 1);
            Artists = _resp.PageItems;
            NrOfArtists = _resp.DbItemsCount;

            //Read all artists from the database
            _resp = await _service.ReadArtistsAsync(UseSeeds, true, null, 0, NrOfArtists);
            Artists = _resp.PageItems;
            NrOfArtists = _resp.DbItemsCount;

            return Page();
        }

        //Inject services just like in WebApi
        public ListOfArtistsModel(IArtistsService service, ILogger<ListOfArtistsModel> logger)
        {
            _service = service;
            _logger = logger;
        }
    }
}
```

</details>

## Step 2: The page

Create `AppRazor/Pages/ListOfArtists.cshtml`. Model it on `ListOfGroups.cshtml`, but:

- The page starts with `@page` and `@model ListOfArtistsModel`.
- Title `List artists`, heading `List of Artists`, and the container id `list-of-artists`.
- Two columns: **Name** (`col-md-8`) and **Birthday** (`col-md-4`). Show the name as `FirstName LastName`.
- `BirthDay` is nullable. Show it as `yyyy-MM-dd`, or leave the cell empty when it has no value.
- Check `Model.Artists is not null`, like the original.

<details>
<summary>Solution: <code>AppRazor/Pages/ListOfArtists.cshtml</code></summary>

**File: `AppRazor/Pages/ListOfArtists.cshtml`**
```razor
@page
@model ListOfArtistsModel
@{
    ViewData["Title"] = "List artists";
}
<!-- Page List of artists -->
<div class="container px-4 py-4" id="list-of-artists">
    <h2 class="pb-2 border-bottom">List of Artists</h2>

    <p>Below are the artists in the database.</p>

    <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
        <div class="col-md-7 col-lg-10">
            <div class="row mb-2 text-center">
                <div class="col-md-8 themed-grid-head-col">Name</div>
                <div class="col-md-4 themed-grid-head-col">Birthday</div>
            </div>

            <div class="row mb-2 text-center">

                @if (Model.Artists is not null)
                {
                    @foreach (var item in Model.Artists)
                    {
                        <div class="col-md-8 themed-grid-col">
                            @item.FirstName @item.LastName
                        </div>
                        <div class="col-md-4 themed-grid-col">
                            @item.BirthDay?.ToString("yyyy-MM-dd")
                        </div>
                    }
                }

            </div>
        </div>
    </div>
</div>
```

</details>

## Step 3: The menu item

In `AppRazor/Pages/Shared/_Layout.cshtml`, find the item **Famous groups** and add an item **Artists** after it. It links to the page with `asp-page`:

<details>
<summary>Solution</summary>

```html
<li class="nav-item"><a asp-area="" asp-page="/ListOfArtists" class="nav-link">Artists</a></li>
```

</details>

## Step 4: Test and commit

```bash
dotnet build GoodMusic.slnx
cd AppRazor && dotnet run --launch-profile http
```

| Check | Expected |
|---|---|
| Menu | Has **Artists** |
| Click **Artists** (`/ListOfArtists`) | A list with the artists' names and birthdays |
| The number of artists | Equals "seeded artists" on **Data overview** |
| Remove the seeds on the **Seed** page, then open **Artists** | An empty list (just the header), no error |

```bash
git add AppRazor
git commit -m "Add ListOfArtists page to AppRazor"
```

---

# Exercise 2: AppMvc, the view `ListOfArtists`

Do the same in AppMvc. The pattern is the same. Only the places differ:

| | AppRazor | AppMvc |
|---|---|---|
| Reading the data | `ListOfArtistsModel.OnGetAsync` | An action in a controller |
| Carrying the data | Properties on the page model | The view model `ViewModels/ListOfArtists.cs` |
| The page | `Pages/ListOfArtists.cshtml` | `Views/Artist/ListOfArtists.cshtml` |
| The URL | `/ListOfArtists` | `/Artist/ListOfArtists` |

The groups are in `GroupController`. Make a **new controller** `ArtistController` for the artists, with the view in `Views/Artist`.

## Step 1: The view model

Create `AppMvc/ViewModels/ListOfArtists.cs`, modelled on `ListOfGroups.cs`.

<details>
<summary>Solution: <code>AppMvc/ViewModels/ListOfArtists.cs</code></summary>

**File: `AppMvc/ViewModels/ListOfArtists.cs`**
```csharp
using Models.Interfaces;

namespace AppMvc.ViewModels
{
	public class ListOfArtists
    {
        public bool UseSeeds { get; set; } = true;
        public List<IArtist> Artists { get; set; }
        public int NrOfArtists { get; set; }
    }
}
```

</details>

## Step 2: The controller

Create `AppMvc/Controllers/ArtistController.cs`. Model it on the start of `GroupController`: inject `IArtistsService`, and add an action `ListOfArtists()` that creates the view model, does the two reads, fills it, and returns `View(vm)`.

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

    public async Task<IActionResult> ListOfArtists()
    {
        //Create the viewModel
        var vm = new ListOfArtists();

        //Read one artist to get the total count of artists in the database
        var _resp = await _art_service.ReadArtistsAsync(vm.UseSeeds, true, null, 0, 1);
        vm.Artists = _resp.PageItems;
        vm.NrOfArtists = _resp.DbItemsCount;

        //Read all artists from the database
        _resp = await _art_service.ReadArtistsAsync(vm.UseSeeds, true, null, 0, vm.NrOfArtists);
        vm.Artists = _resp.PageItems;
        vm.NrOfArtists = _resp.DbItemsCount;

        //Render the View
        return View(vm);
    }
}
```

</details>

By convention `View(vm)` looks for `Views/Artist/ListOfArtists.cshtml`: the folder is the controller name without `Controller`, and the file is the action name.

## Step 3: The view

Create `AppMvc/Views/Artist/ListOfArtists.cshtml`. It has the same content as the Razor Page, except for the first lines: `@model ListOfArtists` (the view model, found through `@using AppMvc.ViewModels` in `_ViewImports.cshtml`), no `@page`, and `@addTagHelper` like in `ListOfGroups.cshtml`.

<details>
<summary>Solution: <code>AppMvc/Views/Artist/ListOfArtists.cshtml</code></summary>

**File: `AppMvc/Views/Artist/ListOfArtists.cshtml`**
```razor
@model ListOfArtists   //typed ViewModel
@{
    ViewData["Title"] = "List artists";
}
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
<!-- Page List of artists -->
<div class="container px-4 py-4" id="list-of-artists">
    <h2 class="pb-2 border-bottom">List of Artists</h2>

    <p>Below are the artists in the database.</p>

    <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
        <div class="col-md-7 col-lg-10">
            <div class="row mb-2 text-center">
                <div class="col-md-8 themed-grid-head-col">Name</div>
                <div class="col-md-4 themed-grid-head-col">Birthday</div>
            </div>

            <div class="row mb-2 text-center">

                @if (Model.Artists is not null)
                {
                    @foreach (var item in Model.Artists)
                    {
                        <div class="col-md-8 themed-grid-col">
                            @item.FirstName @item.LastName
                        </div>
                        <div class="col-md-4 themed-grid-col">
                            @item.BirthDay?.ToString("yyyy-MM-dd")
                        </div>
                    }
                }

            </div>
        </div>
    </div>
</div>
```

</details>

## Step 4: The menu item

In `AppMvc/Views/Shared/_Layout.cshtml`, add **Artists** after **Famous groups**. It links to the controller and the action with `asp-controller` and `asp-action`:

<details>
<summary>Solution</summary>

```html
<li class="nav-item"><a asp-area="" asp-controller="Artist" asp-action="ListOfArtists" class="nav-link">Artists</a></li>
```

</details>

## Step 5: Test and commit

```bash
dotnet build GoodMusic.slnx
cd AppMvc && dotnet run --launch-profile http
```

| Check | Expected |
|---|---|
| Menu | Has **Artists** |
| Click **Artists** (`/Artist/ListOfArtists`) | The same list as in AppRazor |
| The number of artists | Equals "seeded artists" on **Data overview** |
| Remove the seeds, then open **Artists** | An empty list, no error |

```bash
git add AppMvc
git commit -m "Add ListOfArtists view to AppMvc"
```

---

## Done when
- [ ] AppRazor has `Pages/ListOfArtists.cshtml(.cs)`, and AppMvc has `ArtistController`, `ViewModels/ListOfArtists.cs` and `Views/Artist/ListOfArtists.cshtml`.
- [ ] Both menus have **Artists**, and the lists show name and birthday for every seeded artist.
- [ ] The two lists have as many rows as "seeded artists" on **Data overview**.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors.
