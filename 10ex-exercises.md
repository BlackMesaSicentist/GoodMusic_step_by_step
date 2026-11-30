# Exercises: Search in the artist list

The list of artists is paginated, and each name links to a details page. In these exercises you add a **search box** above the list. The user types some text, clicks **Search**, and the list shows only the artists whose first name or last name contains the text. The pagination keeps working inside the search result.

- **Exercise 1:** AppRazor, the page `ListOfArtists`.
- **Exercise 2:** AppMvc, the action and view `ListOfArtists`.

## Prerequisites
- You have finished `7ex-exercises.md`, `8ex-exercises.md` and `9ex-exercises.md`: both apps have a paginated list of artists (`ListOfArtists`) with links to `ViewArtist`.
- The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors), and the database is running with seeded data (use the **Seed** page if needed).
- Ports when you run with `dotnet run --launch-profile http`: AppMvc `http://localhost:5204`, AppRazor `http://localhost:5183`.

---

# Part 0: Understand the idea

## The service already supports searching

Open `DbRepos/ArtistsDbRepos.cs` and read `ReadArtistsAsync`. The third parameter is a `filter`:

```csharp
.Where(i => (i.Seeded == seeded) &&
            (i.FirstName.ToLower().Contains(filter) ||
             i.LastName.ToLower().Contains(filter)))
```

Both the count (`DbItemsCount`) and the page of items use the **same** filter. So with a filter, `DbItemsCount` is the number of artists that **match**, and the pagination is calculated from that. You have so far passed `null`, which means "no filter". Now you pass the text the user typed.

So the service needs no change. The work is in the page.

## A search needs two ways to reach the page

| | How | What carries the search text |
|---|---|---|
| **Search button** | A form **POST** | The form field `SearchFilter` |
| **Page links** (`«`, `1`, `2`, `»`) | A **GET** to the same page | The address, `?pagenr=2&search=the` |

The page links must repeat the search text. Otherwise page 2 would show page 2 of **all** artists. That is done with one more route value in every link, `asp-route-search`.

| | AppRazor | AppMvc |
|---|---|---|
| GET handler | `OnGetAsync(int pagenr, string search)` | `ListOfArtists(int pagenr, string search)` |
| POST handler (the Search button) | `OnPostSearchAsync()` | `SearchArtist(ListOfArtists vm)`, with `[HttpPost]` and `[ValidateAntiForgeryToken]` |
| Where the text is held | `[BindProperty] SearchFilter` on the page model | `SearchFilter` on the view model |
| The button | `asp-page-handler="Search"` | `asp-controller="Artist" asp-action="SearchArtist"` |
| Links in the pagination | `asp-page="/ListOfArtists" asp-route-search="@Model.SearchFilter"` | `asp-controller="Artist" asp-action="ListOfArtists" asp-route-search="@Model.SearchFilter"` |

## Model binding of the form

`<input asp-for="SearchFilter">` produces an input called `SearchFilter`. When the form is posted, ASP.NET binds the typed text into the property `SearchFilter`:

- In **Razor Pages**, a property is only bound from a form when it has `[BindProperty]`.
- In **MVC**, the action takes the whole view model as a parameter (`ListOfArtists vm`), and every property that has a matching form field is bound.

The form must contain the list too, so the whole list is wrapped in a `<form method="post">`. The pagination and name links are normal links, and are not submitted.

---

# Exercise 1: AppRazor

## Step 1: The page model

Open `AppRazor/Pages/ListOfArtists.cshtml.cs`. Make these changes:

1. Add `[BindProperty] public string SearchFilter { get; set; } = null;`.
2. Change `OnGetAsync` to take `string search` as well. Store it in `SearchFilter`, and pass `SearchFilter` as the filter in `ReadArtistsAsync`.
3. Add `OnPostSearchAsync()`. It does the same read with `SearchFilter` (the page number is 0, the first page), updates the pagination and returns `Page()`.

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

        //ModelBinding for the form
        [BindProperty]
        public string SearchFilter { get; set; } = null;

        //will execute on a Get request
        public async Task<IActionResult> OnGetAsync(int pagenr, string search)
        {
            ThisPageNr = pagenr;
            SearchFilter = search;

            //Use the Service
            var resp = await _service.ReadArtistsAsync(UseSeeds, true, SearchFilter, ThisPageNr, PageSize);
            Artists = resp.PageItems;
            NrOfArtists = resp.DbItemsCount;

            //Pagination
            UpdatePagination(resp.DbItemsCount);

            return Page();
        }

        //will execute when the Search button is clicked
        public async Task<IActionResult> OnPostSearchAsync()
        {
            //Use the Service
            var resp = await _service.ReadArtistsAsync(UseSeeds, true, SearchFilter, ThisPageNr, PageSize);
            Artists = resp.PageItems;
            NrOfArtists = resp.DbItemsCount;

            //Pagination
            UpdatePagination(resp.DbItemsCount);

            //Page is rendered as the postback is part of the form tag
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

Open `AppRazor/Pages/ListOfArtists.cshtml`. Make these changes:

1. Under the introduction, add a line that shows the number of artists that match: `The database contains @Model.NrOfArtists artists with the search criteria`.
2. Wrap the grid (`<div class="row row-cols-1 ...">`) in `<form method="post" class="needs-validation" novalidate> ... </form>`.
3. At the top of the form, add a search input (`asp-for="SearchFilter"`, `type="search"`) and a button **Search** with `asp-page-handler="Search"`.
4. Add `asp-route-search="@Model.SearchFilter"` to **all three kinds** of pagination links: previous, the numbered links and next.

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
    <p>The database contains @Model.NrOfArtists artists with the search criteria</p>

    <form method="post" class="needs-validation" novalidate>
        <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
            <div class="col-md-7 col-lg-10">
                <div class="row mb-2 text-center">
                    <!-- Search filter-->
                    <div class="row mb-2 text-center">
                        <div class="col-md-6 ">
                            <input asp-for="SearchFilter" class="form-control" type="search" placeholder="Search" aria-label="Search">
                        </div>
                        <div class="col-md-2 ">
                            <button asp-page-handler="Search" class="btn btn-outline-success" type="submit">Search</button>
                        </div>
                    </div>
                </div>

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
                                <a asp-page="/ViewArtist" asp-route-id="@item.ArtistId">
                                    @item.FirstName @item.LastName
                                </a>
                            </div>
                            <div class="col-md-4 themed-grid-col">
                                @item.BirthDay?.ToString("yyyy-MM-dd")
                            </div>
                        }
                        <nav aria-label="Standard pagination example">
                            <ul class="pagination">
                                <li class="page-item">
                                    <a class="page-link" asp-page="/ListOfArtists" asp-route-pagenr="@Model.PrevPageNr" asp-route-search="@Model.SearchFilter" aria-label="Previous">
                                        <span aria-hidden="true">&laquo;</span>
                                    </a>
                                </li>
                                @for (int i = 0; i < Model.NrVisiblePages; i++)
                                {
                                    <li class="page-item">
                                        <a class="page-link" asp-page="/ListOfArtists" asp-route-pagenr="@i" asp-route-search="@Model.SearchFilter">@(i + 1)</a>
                                    </li>
                                }
                                <li class="page-item">
                                    <a class="page-link" asp-page="/ListOfArtists" asp-route-pagenr="@Model.NextPageNr" asp-route-search="@Model.SearchFilter" aria-label="Next">
                                        <span aria-hidden="true">&raquo;</span>
                                    </a>
                                </li>
                            </ul>
                        </nav>
                    }

                </div>
            </div>
        </div>
    </form>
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
| Open **Artists** | The search box is empty, and the text says the number of all artists |
| Search for a first name that exists, such as `gandalf` | Only artists with that text in the first or last name. The text shows how many |
| Search for something that matches many artists, such as `the`, and click page `2` | The address is `/ListOfArtists?pagenr=1&search=the`, the box still says `the`, and you see page 2 **of the search result** |
| Click `»` and `«` in the result | You stay inside the search result |
| Search for nonsense, such as `qqqq` | An empty list, the text says 0 artists, and there is no error |
| Clear the box and click **Search** | All artists are back |
| Click a name in the result | The details page opens |

```bash
git add AppRazor
git commit -m "Add search to ListOfArtists in AppRazor"
```

---

# Exercise 2: AppMvc

Do the same in AppMvc. The pattern is the same. Only the places differ (see the table in Part 0).

## Step 1: The view model

Open `AppMvc/ViewModels/ListOfArtists.cs`. Add the property `SearchFilter`.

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

        //ModelBinding for the form
        public string SearchFilter { get; set; } = null;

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

Open `AppMvc/Controllers/ArtistController.cs`. Make these changes:

1. `ListOfArtists` takes `string search` as well. Store it in `SearchFilter` of the view model, and pass `vm.SearchFilter` as the filter.
2. Add the action `SearchArtist(ListOfArtists vm)`. It needs `[HttpPost]` and `[ValidateAntiForgeryToken]` (the form tag helper adds the token to the form). It reads with `vm.SearchFilter`, updates the pagination, and returns `View("ListOfArtists", vm)`. The view name must be given, since the default view would be `SearchArtist`.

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

    public async Task<IActionResult> ListOfArtists(int pagenr, string search)
    {
        //Create the viewModel
        var vm = new ListOfArtists() { ThisPageNr = pagenr, SearchFilter = search };

        //Use the Service
        var _resp = await _art_service.ReadArtistsAsync(vm.UseSeeds, true, vm.SearchFilter, vm.ThisPageNr, vm.PageSize);
        vm.Artists = _resp.PageItems;
        vm.NrOfArtists = _resp.DbItemsCount;

        //Pagination
        vm.UpdatePagination(_resp.DbItemsCount);

        //Render the View
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SearchArtist(ListOfArtists vm)
    {
        //Use the Service
        var _resp = await _art_service.ReadArtistsAsync(vm.UseSeeds, true, vm.SearchFilter, vm.ThisPageNr, vm.PageSize);
        vm.Artists = _resp.PageItems;
        vm.NrOfArtists = _resp.DbItemsCount;

        //Pagination
        vm.UpdatePagination(_resp.DbItemsCount);

        //Render the View
        return View("ListOfArtists", vm);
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

Open `AppMvc/Views/Artist/ListOfArtists.cshtml` and make the same changes as in AppRazor. The button is `asp-controller="Artist" asp-action="SearchArtist"`, and the pagination links have `asp-route-search="@Model.SearchFilter"`.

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
    <p>The database contains @Model.NrOfArtists artists with the search criteria</p>

    <form method="post" class="needs-validation" novalidate>
        <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
            <div class="col-md-7 col-lg-10">
                <div class="row mb-2 text-center">
                    <!-- Search filter-->
                    <div class="row mb-2 text-center">
                        <div class="col-md-6 ">
                            <input asp-for="SearchFilter" class="form-control" type="search" placeholder="Search" aria-label="Search">
                        </div>
                        <div class="col-md-2 ">
                            <button asp-controller="Artist" asp-action="SearchArtist" class="btn btn-outline-success" type="submit">Search</button>
                        </div>
                    </div>
                </div>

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
                                <a asp-controller="Artist" asp-action="ViewArtist" asp-route-id="@item.ArtistId">
                                    @item.FirstName @item.LastName
                                </a>
                            </div>
                            <div class="col-md-4 themed-grid-col">
                                @item.BirthDay?.ToString("yyyy-MM-dd")
                            </div>
                        }
                        <nav aria-label="Standard pagination example">
                            <ul class="pagination">
                                <li class="page-item">
                                    <a class="page-link" asp-controller="Artist" asp-action="ListOfArtists" asp-route-pagenr="@Model.PrevPageNr" asp-route-search="@Model.SearchFilter" aria-label="Previous">
                                        <span aria-hidden="true">&laquo;</span>
                                    </a>
                                </li>
                                @for (int i = 0; i < Model.NrVisiblePages; i++)
                                {
                                    <li class="page-item">
                                        <a class="page-link" asp-controller="Artist" asp-action="ListOfArtists" asp-route-pagenr="@i" asp-route-search="@Model.SearchFilter">@(i + 1)</a>
                                    </li>
                                }
                                <li class="page-item">
                                    <a class="page-link" asp-controller="Artist" asp-action="ListOfArtists" asp-route-pagenr="@Model.NextPageNr" asp-route-search="@Model.SearchFilter" aria-label="Next">
                                        <span aria-hidden="true">&raquo;</span>
                                    </a>
                                </li>
                            </ul>
                        </nav>
                    }

                </div>
            </div>
        </div>
    </form>
</div>
```

</details>

## Step 4: Test and commit

```bash
dotnet build GoodMusic.slnx
cd AppMvc && dotnet run --launch-profile http
```

Run the same checks as for AppRazor. The address of the list is `/Artist/ListOfArtists?pagenr=1&search=the`.

```bash
git add AppMvc
git commit -m "Add search to ListOfArtists in AppMvc"
```

---

## Done when
- [ ] Both lists have a search box and a **Search** button above the list.
- [ ] A search shows only artists whose first or last name contains the text, and the page says how many.
- [ ] The pagination links keep the search text (`?pagenr=...&search=...`), so paging stays inside the result.
- [ ] A search with no matches shows an empty list without an error.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors.
