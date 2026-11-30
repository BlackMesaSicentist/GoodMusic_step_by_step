# Exercises: Pagination of the artist list

In the previous exercises you made a list of all artists (`ListOfArtists`). The seeded database has about 100 artists, and the list is getting long. In these exercises you add **pagination**: the list shows 10 artists at a time, with page links below the list.

- **Exercise 1:** AppRazor, the page `ListOfArtists`.
- **Exercise 2:** AppMvc, the action and view `ListOfArtists`.

## Prerequisites
- You have finished the exercises in `7ex-exercises.md`. AppRazor has `Pages/ListOfArtists.cshtml(.cs)`, AppMvc has `ArtistController`, `ViewModels/ListOfArtists.cs` and `Views/Artist/ListOfArtists.cshtml`, and both menus have **Artists**.
- The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors), and the database is running with seeded data (use the **Seed** page if needed).
- Ports when you run with `dotnet run --launch-profile http`: AppMvc `http://localhost:5204`, AppRazor `http://localhost:5183`.

---

# Part 0: Understand the idea

## From "read all" to "read one page"

Your list reads artists twice: one artist to get `DbItemsCount`, then **all** artists. With pagination you read **only the page you show**, in **one** call:

```csharp
//Before: two reads
var _resp = await _service.ReadArtistsAsync(UseSeeds, true, null, 0, 1);
_resp = await _service.ReadArtistsAsync(UseSeeds, true, null, 0, NrOfArtists);

//After: one read of one page
var resp = await _service.ReadArtistsAsync(UseSeeds, true, null, ThisPageNr, PageSize);
```

`ReadArtistsAsync` reads page number `pageNumber` (the first page is **0**) of size `pageSize`. The repository does `Skip(pageNumber * pageSize).Take(pageSize)`. And `DbItemsCount` is still the number of **all** artists in the database, whatever the page size. That is why one call is enough: you get the page **and** the total.

## What the page needs to know

| Value | Meaning | Calculated as |
|---|---|---|
| `PageSize` | Artists per page | `10` (a fixed value) |
| `ThisPageNr` | The page being shown, from 0 | Taken from the request (`pagenr`) |
| `NrOfPages` | How many pages there are | `Math.Ceiling((double)nrOfItems / PageSize)` |
| `PrevPageNr` | The page the "previous" link goes to | `Math.Max(0, ThisPageNr - 1)` |
| `NextPageNr` | The page the "next" link goes to | `Math.Min(NrOfPages - 1, ThisPageNr + 1)` |
| `NrVisiblePages` | How many numbered page links to show | `Math.Min(10, NrOfPages)` |

**Check yourself:** with 99 artists and `PageSize` 10, what is `NrOfPages`? What is `NextPageNr` on the last page? What is `PrevPageNr` on page 0?

> **Hint: the calculation**
> ```csharp
> private void UpdatePagination(int nrOfItems)
> {
>     NrOfPages = (int)Math.Ceiling((double)nrOfItems / PageSize);
>     PrevPageNr = Math.Max(0, ThisPageNr - 1);
>     NextPageNr = Math.Min(NrOfPages - 1, ThisPageNr + 1);
>     NrVisiblePages = Math.Min(10, NrOfPages);
> }
> ```
> `Math.Max` and `Math.Min` keep the previous and next links inside the list of pages.

## How the page number reaches the code

The page links look like `/ListOfArtists?pagenr=3`. The number comes in as a **query string** value, and ASP.NET binds it to a method parameter with the same name:

| | AppRazor | AppMvc |
|---|---|---|
| Handler | `OnGetAsync(int pagenr)` | `ListOfArtists(int pagenr)` |
| Link in the view | `asp-page="/ListOfArtists" asp-route-pagenr="@i"` | `asp-controller="Artist" asp-action="ListOfArtists" asp-route-pagenr="@i"` |

When `pagenr` is not in the address (the first visit), the parameter is `0`. That is the first page.

## The pagination in the page

The Bootstrap component `pagination` is a list of links. It has a "previous" link, one link for each visible page, and a "next" link:

```razor
<nav aria-label="Standard pagination example">
    <ul class="pagination">
        <li class="page-item"> previous: asp-route-pagenr="@Model.PrevPageNr" </li>
        @for (int i = 0; i < Model.NrVisiblePages; i++)
        {
            <li class="page-item"> page link: asp-route-pagenr="@i", text "@(i + 1)" </li>
        }
        <li class="page-item"> next: asp-route-pagenr="@Model.NextPageNr" </li>
    </ul>
</nav>
```

The page numbers are 0-based in the code and 1-based in the text (`@(i + 1)`).

---

# Exercise 1: AppRazor

## Step 1: The page model

Open `AppRazor/Pages/ListOfArtists.cshtml.cs`. Make these changes:

1. Add the pagination properties: `NrOfPages`, `PageSize` (read-only, `10`), `ThisPageNr`, `PrevPageNr`, `NextPageNr` and `NrVisiblePages`.
2. Change `OnGetAsync` to take `int pagenr`, set `ThisPageNr`, read **one page** with a single call, and call `UpdatePagination`.
3. Add the private method `UpdatePagination(int nrOfItems)` from the hint.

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

        //Pagination
        public int NrOfPages { get; set; }
        public int PageSize { get; } = 10;

        public int ThisPageNr { get; set; } = 0;
        public int PrevPageNr { get; set; } = 0;
        public int NextPageNr { get; set; } = 0;
        public int NrVisiblePages { get; set; } = 0;

        //will execute on a Get request
        public async Task<IActionResult> OnGetAsync(int pagenr)
        {
            ThisPageNr = pagenr;

            //Use the Service
            var resp = await _service.ReadArtistsAsync(UseSeeds, true, null, ThisPageNr, PageSize);
            Artists = resp.PageItems;
            NrOfArtists = resp.DbItemsCount;

            //Pagination
            UpdatePagination(resp.DbItemsCount);

            return Page();
        }

        private void UpdatePagination(int nrOfItems)
        {
            //Pagination
            NrOfPages = (int)Math.Ceiling((double)nrOfItems / PageSize);
            PrevPageNr = Math.Max(0, ThisPageNr - 1);
            NextPageNr = Math.Min(NrOfPages - 1, ThisPageNr + 1);
            NrVisiblePages = Math.Min(10, NrOfPages);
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

Open `AppRazor/Pages/ListOfArtists.cshtml`. Add the pagination, **after** the `foreach` that lists the artists and still inside the `if (Model.Artists is not null)` block. Use `asp-page="/ListOfArtists"` and `asp-route-pagenr` for the links.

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
                    <nav aria-label="Standard pagination example">
                        <ul class="pagination">
                            <li class="page-item">
                                <a class="page-link" asp-page="/ListOfArtists" asp-route-pagenr="@Model.PrevPageNr" aria-label="Previous">
                                    <span aria-hidden="true">&laquo;</span>
                                </a>
                            </li>
                            @for (int i = 0; i < Model.NrVisiblePages; i++)
                            {
                                <li class="page-item">
                                    <a class="page-link" asp-page="/ListOfArtists" asp-route-pagenr="@i">@(i + 1)</a>
                                </li>
                            }
                            <li class="page-item">
                                <a class="page-link" asp-page="/ListOfArtists" asp-route-pagenr="@Model.NextPageNr" aria-label="Next">
                                    <span aria-hidden="true">&raquo;</span>
                                </a>
                            </li>
                        </ul>
                    </nav>
                }

            </div>
        </div>
    </div>
</div>
```

</details>

## Step 3: Test and commit

```bash
dotnet build GoodMusic.slnx
cd AppRazor && dotnet run --launch-profile http
```

| Check | Expected |
|---|---|
| Open **Artists** (`/ListOfArtists`) | Exactly 10 artists, and under the list: `«`, page links `1` to `10`, `»` |
| Click `2` | The address is `/ListOfArtists?pagenr=1`, and the list shows other artists |
| Click `»` repeatedly | Goes forward, and **stops** on the last page (the next link stays on the last page) |
| Click `«` on page 1 | Stays on page 1 |
| Open `/ListOfArtists?pagenr=9` | The last page, with 9 artists (99 artists in 10 pages, if you have 99) |
| Count the page links | `NrOfPages`. With 99 artists, 10 links |

**Note:** the page number comes from the address, so it can be anything. `?pagenr=10` (past the last page) gives an empty list. `?pagenr=-1` gives an error page, because a negative number cannot be used as the number of rows to skip. The links on the page never produce such numbers. Guarding against them by hand-typed addresses is outside these exercises.

```bash
git add AppRazor
git commit -m "Add pagination to ListOfArtists in AppRazor"
```

---

# Exercise 2: AppMvc

Do the same in AppMvc. The pattern is the same. Only the places differ:

| | AppRazor | AppMvc |
|---|---|---|
| Pagination values and `UpdatePagination` | In the page model | In the view model `ViewModels/ListOfArtists.cs` |
| Reading one page | `OnGetAsync(int pagenr)` | `ArtistController.ListOfArtists(int pagenr)` |
| Page links | `asp-page` | `asp-controller` and `asp-action` |

## Step 1: The view model

Open `AppMvc/ViewModels/ListOfArtists.cs`. Add the pagination properties and the **public** method `UpdatePagination(int nrOfItems)`. It is on the view model, because the view model holds the values.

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

        //Pagination
        public int NrOfPages { get; set; }
        public int PageSize { get; } = 10;

        public int ThisPageNr { get; set; } = 0;
        public int PrevPageNr { get; set; } = 0;
        public int NextPageNr { get; set; } = 0;
        public int NrVisiblePages { get; set; } = 0;

        public void UpdatePagination(int nrOfItems)
        {
            //Pagination
            NrOfPages = (int)Math.Ceiling((double)nrOfItems / PageSize);
            PrevPageNr = Math.Max(0, ThisPageNr - 1);
            NextPageNr = Math.Min(NrOfPages - 1, ThisPageNr + 1);
            NrVisiblePages = Math.Min(10, NrOfPages);
        }
    }
}
```

</details>

## Step 2: The controller

Open `AppMvc/Controllers/ArtistController.cs`. Change the action to take `int pagenr`, set it in the view model (`ThisPageNr`), read **one page** with a single call, and call `vm.UpdatePagination(...)`.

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
}
```

</details>

## Step 3: The view

Open `AppMvc/Views/Artist/ListOfArtists.cshtml` and add the pagination after the `foreach`, like in AppRazor. The links use `asp-controller="Artist" asp-action="ListOfArtists"` and `asp-route-pagenr`.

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
                    <nav aria-label="Standard pagination example">
                        <ul class="pagination">
                            <li class="page-item">
                                <a class="page-link" asp-controller="Artist" asp-action="ListOfArtists" asp-route-pagenr="@Model.PrevPageNr" aria-label="Previous">
                                    <span aria-hidden="true">&laquo;</span>
                                </a>
                            </li>
                            @for (int i = 0; i < Model.NrVisiblePages; i++)
                            {
                                <li class="page-item">
                                    <a class="page-link" asp-controller="Artist" asp-action="ListOfArtists" asp-route-pagenr="@i">@(i + 1)</a>
                                </li>
                            }
                            <li class="page-item">
                                <a class="page-link" asp-controller="Artist" asp-action="ListOfArtists" asp-route-pagenr="@Model.NextPageNr" aria-label="Next">
                                    <span aria-hidden="true">&raquo;</span>
                                </a>
                            </li>
                        </ul>
                    </nav>
                }

            </div>
        </div>
    </div>
</div>
```

</details>

## Step 4: Test and commit

```bash
dotnet build GoodMusic.slnx
cd AppMvc && dotnet run --launch-profile http
```

Run the same checks as for AppRazor, with the address `/Artist/ListOfArtists?pagenr=...`.

```bash
git add AppMvc
git commit -m "Add pagination to ListOfArtists in AppMvc"
```

---

## Done when
- [ ] Both lists show 10 artists at a time, with `«`, numbered links and `»` under the list.
- [ ] The page links go to `?pagenr=0`, `?pagenr=1`, and so on, and show different artists.
- [ ] The previous and next links stop at the first and the last page.
- [ ] The artists are read with **one** call to `ReadArtistsAsync` per page, with `ThisPageNr` and `PageSize`.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors.
