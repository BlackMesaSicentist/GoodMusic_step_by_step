# Exercises: Search by genre with an enum picker

The list of music groups (`AppRazor/Pages/ListOfGroups`) has a **text search**. In these exercises you replace the text box with a picker that is filled from the enum `MusicGenre` (Rock, Blues, Jazz, Metal), so the user lists the music groups **of one selected genre**.

- **Exercise 1:** the genre as a **drop-down** (`<select>`).
- **Exercise 2:** the genre as **radio buttons**.

Both exercises work on `ListOfGroups` in **AppRazor**.

## Prerequisites
- You are on branch `10ex-list-search`. `AppRazor` has the paginated, searchable `ListOfGroups` page, and links to `ViewGroup`. The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors).
- The database is running and has seeded data (use the **Seed** page if the list is empty).
- Run AppRazor with `dotnet run --launch-profile http`: `http://localhost:5183`.

---

# Part 0: Study the pattern

## The study page `EnumPick`

Open the study solution `WebAppStudies/AppStudiesRazor/Pages/Studies/Picker/EnumPick.cshtml.cs` and `EnumPick.cshtml`. It shows how to pick a value of an **enum** in three ways. Study the first two.

**The page model**

```csharp
public enum Animals { Zebra, Tiger, Lion, Elephant }

//ModelBinding for Selections
[BindProperty]
public Animals? SelectedAnimal1 { get; set; } = null;   //drop-down
[BindProperty]
public Animals? SelectedAnimal2 { get; set; } = null;   //radio buttons
```

- The selection is a **nullable enum** (`Animals?`). `null` means that nothing has been picked.
- `[BindProperty]` makes Razor Pages put the posted value into the property.

**The drop-down**

```razor
<select asp-for="SelectedAnimal1" asp-items="Html.GetEnumSelectList<WebAppStudies.Pages.Animals>()" class="form-control" id="animals">
    <option value="">Pick one</option>
</select>
```

- `Html.GetEnumSelectList<T>()` creates the `<option>` list from the enum, so no list is written by hand.
- `asp-for` binds the `<select>` to the property, and marks the right option as selected.
- The extra `<option value="">` is the "nothing picked" choice. An empty value binds to `null`.

**The radio buttons**

```razor
@foreach (var item in Html.GetEnumSelectList<WebAppStudies.Pages.Animals>())
{
    <div class="form-check">
        <input asp-for="SelectedAnimal2" class="form-check-input" type="radio" id="animal-@item.Value" value="@item.Value">
        <label class="form-check-label" for="animal-@item.Value">@item.Text</label>
    </div>
}
```

- One `<input type="radio">` is made for each enum value, in a `foreach`.
- All radios use the **same** `asp-for`, so they get the same `name`, and only one can be selected.
- `item.Value` is the number of the enum value (`"0"`, `"1"`...) and `item.Text` is its name. Each radio needs a **unique `id`**, which is why the id contains `item.Value`.

## What `ListOfGroups` has today

| Part | Today |
|---|---|
| The page model | `[BindProperty] string SearchFilter`, a GET handler `OnGetAsync(int pagenr, string search)` and a POST handler `OnPostSearchAsync()` |
| The read | `ReadMusicGroupsAsync(UseSeeds, false, SearchFilter, ThisPageNr, PageSize)` |
| The page | A `<input asp-for="SearchFilter" type="search">`, a **Search** button, and `asp-route-search="@Model.SearchFilter"` on all pagination links |

## The idea

The service takes a `string filter`. The repository keeps the music groups whose name, **genre name** or established year contains the filter text (not case sensitive). So a genre can be used as a filter by passing **its name**: `MusicGenre.Jazz` becomes `"Jazz"`. The service needs no change.

| Today | After the exercises |
|---|---|
| `string SearchFilter` | `MusicGenre? SelectedGenre` |
| `OnGetAsync(int pagenr, string search)` | `OnGetAsync(int pagenr, MusicGenre? genre)` |
| Filter: `SearchFilter` | Filter: `SelectedGenre?.ToString()` (`null` when nothing is picked, which means no filter) |
| `<input type="search">` | `<select>`, then radio buttons |
| `asp-route-search="@Model.SearchFilter"` | `asp-route-genre="@Model.SelectedGenre"` |

The pagination links must repeat the selected genre, as they repeated the search text. In the address it looks like `/ListOfGroups?pagenr=1&genre=Jazz`. ASP.NET converts the text `Jazz` to `MusicGenre.Jazz`.

> **A note on the filter.** The filter text is also compared with the name and the year of each group. A genre name can therefore match a group *called* "Rock Stars". It is not a problem with the seeded data, where the genre counts add up to the total, but keep it in mind. A search that is exactly about the genre needs a new parameter in the service. That is outside these exercises.

---

# Exercise 1: The genre as a drop-down

## Step 1: The page model

Open `AppRazor/Pages/ListOfGroups.cshtml.cs`. Make these changes:

1. Replace `SearchFilter` with `[BindProperty] public MusicGenre? SelectedGenre { get; set; } = null;`. `MusicGenre` is in the namespace `Models.Interfaces`, which the file already uses.
2. Change `OnGetAsync` to take `MusicGenre? genre`, and store it in `SelectedGenre`.
3. In **both** reads (`OnGetAsync` and `OnPostSearchAsync`), pass `SelectedGenre?.ToString()` as the filter.

<details>
<summary>Solution: <code>AppRazor/Pages/ListOfGroups.cshtml.cs</code></summary>

**File: `AppRazor/Pages/ListOfGroups.cshtml.cs`**
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Models.Interfaces;
using Services;

namespace AppRazor.Pages
{
    public class ListOfGroupsModel : PageModel
    {
        readonly IMusicGroupsService _service = null;
        readonly ILogger<ListOfGroupsModel> _logger = null;

        [BindProperty]
        public bool UseSeeds { get; set; } = true;
        
        public List<IMusicGroup> MusicGroups { get; set; }

        public int NrOfGroups { get; set; }

        //Pagination
        public int NrOfPages { get; set; }
        public int PageSize { get; } = 10;

        public int ThisPageNr { get; set; } = 0;
        public int PrevPageNr { get; set; } = 0;
        public int NextPageNr { get; set; } = 0;
        public int NrVisiblePages { get; set; } = 0;

        //ModelBinding for the form. null means all genres
        [BindProperty]
        public MusicGenre? SelectedGenre { get; set; } = null;

        //will execute on a Get request
        public async Task<IActionResult> OnGetAsync(int pagenr, MusicGenre? genre)
        {   
            ThisPageNr = pagenr;
            SelectedGenre = genre;

            //Use the Service. The name of the genre is used as the filter
            var resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, SelectedGenre?.ToString(), ThisPageNr, PageSize);
            MusicGroups = resp.PageItems;
            NrOfGroups = resp.DbItemsCount;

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

        public async Task<IActionResult> OnPostSearchAsync()
        {
            //Use the Service
            var resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, SelectedGenre?.ToString(), ThisPageNr, PageSize);
            MusicGroups = resp.PageItems;
            NrOfGroups = resp.DbItemsCount;

            //Pagination
            UpdatePagination(resp.DbItemsCount);

            //Page is rendered as the postback is part of the form tag
            return Page();
        }

        //Inject services just like in WebApi
        public ListOfGroupsModel(IMusicGroupsService service, ILogger<ListOfGroupsModel> logger)
        {
            _service = service;
            _logger = logger;
        }
    }
}
```

</details>

## Step 2: The page

Open `AppRazor/Pages/ListOfGroups.cshtml`. Make these changes:

1. Add `@using Models.Interfaces` under `@model`, so the page can name `MusicGenre`.
2. Replace the search `<input>` with a `<select>` bound to `SelectedGenre`, filled with `Html.GetEnumSelectList<MusicGenre>()`. Add an empty first option **All genres**.
3. Change the button text from **Search** to **Show** (the handler `Search` stays).
4. Replace `asp-route-search="@Model.SearchFilter"` with `asp-route-genre="@Model.SelectedGenre"` in the **three** kinds of pagination links.

<details>
<summary>Solution: <code>AppRazor/Pages/ListOfGroups.cshtml</code></summary>

**File: `AppRazor/Pages/ListOfGroups.cshtml`**
```razor
@page
@model ListOfGroupsModel
@using Models.Interfaces
@{
    ViewData["Title"] = "List groups";
}
<!-- Page List of groups -->
<div class="container px-4 py-4" id="list-of-groups">
    <h2 class="pb-2 border-bottom">List of Music bands</h2>

    <p>Below are some of the worlds most famous Music bands.</p>
    <p>The database contains @Model.NrOfGroups music groups with the search criteria</p>

    <form method="post" class="needs-validation" novalidate>
        <label class="form-check-label" for="useSeeds">Use seeded data</label>
        <input asp-for="UseSeeds" class="form-check-input" type="checkbox" id="useSeeds">
        <div class="row row-cols-1 row-cols-lg-4 align-items-stretch g-4 py-5">
            <div class="col-md-7 col-lg-10">
                <div class="row mb-2 text-center">
                    <!-- Genre picker-->
                    <div class="row mb-2 text-center">
                        <div class="col-md-6 ">
                            <select asp-for="SelectedGenre" asp-items="Html.GetEnumSelectList<MusicGenre>()" class="form-select" aria-label="Genre">
                                <option value="">All genres</option>
                            </select>
                        </div>
                        <div class="col-md-2 ">
                            <button asp-page-handler="Search" class="btn btn-outline-success" type="submit">Show</button>
                        </div>
                    </div>
                </div>
                <div class="row mb-2 text-center">
                    <!-- This is where selected item id will be stored -->
                    <input type="hidden" name="groupId" data-seido-selected-item-id-target />

                    <div class="col-md-12 themed-grid-head-col">Group Name</div>
                </div>

                <div class="row mb-2 text-center">

                        @if (Model.MusicGroups is not null)
                        {
                            @foreach (var item in Model.MusicGroups)
                            {
                                <div class="col-md-12 themed-grid-col">
                                    <a asp-page="/ViewGroup" asp-route-id="@item.MusicGroupId">
                                        @item.Name
                                    </a>
                                </div>
                            }
                            <nav aria-label="Standard pagination example">
                                <ul class="pagination">
                                    <li class="page-item">
                                        <a class="page-link" asp-page="/ListOfGroups" asp-route-pagenr="@Model.PrevPageNr" asp-route-genre="@Model.SelectedGenre" aria-label="Previous">
                                            <span aria-hidden="true">&laquo;</span>
                                        </a>
                                    </li>
                                    @for (int i = 0; i < Model.NrVisiblePages; i++)
                                    {
                                        <li class="page-item">
                                            <a class="page-link" asp-page="/ListOfGroups" asp-route-pagenr="@i" asp-route-genre="@Model.SelectedGenre">@(i + 1)</a>
                                        </li>

                                    }
                                    <li class="page-item">
                                        <a class="page-link" asp-page="/ListOfGroups" asp-route-pagenr="@Model.NextPageNr" asp-route-genre="@Model.SelectedGenre" aria-label="Next">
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

## Step 3: Test

```bash
dotnet build GoodMusic.slnx
cd AppRazor && dotnet run --launch-profile http
```

| Check | Expected |
|---|---|
| Open **Famous groups** | A drop-down with **All genres**, Rock, Blues, Jazz, Metal, and all music groups in the list |
| Pick **Jazz** and click **Show** | Only Jazz groups. The text says how many. **Jazz** is still selected in the drop-down |
| Click page `2` of the result | The address is `/ListOfGroups?pagenr=1&genre=Jazz`, **Jazz** is still selected, and you see page 2 of the Jazz groups |
| Click `»` and `«` | You stay inside the Jazz groups |
| Pick **All genres** and click **Show** | All groups again |
| Type `/ListOfGroups?genre=Metal` in the address bar | Metal groups, and **Metal** selected |
| Add up the counts for the four genres | They add up to the count for **All genres** |
| Click a group name | The details page opens |

## Step 4: Commit

```bash
git add AppRazor
git commit -m "Search by genre with an enum drop-down in AppRazor ListOfGroups"
```

---

# Exercise 2: The genre as radio buttons

The data and the handlers stay the same. Only the **markup** of the picker changes: the property `SelectedGenre`, the handlers and the pagination links are already right. That is the point of model binding: the page model does not know how the user picks.

## Step 1: Replace the drop-down

Open `AppRazor/Pages/ListOfGroups.cshtml`. Replace the `<div class="col-md-6 ">` that contains the `<select>` with a block of radio buttons:

1. One radio for **All genres**, with `value=""`. It is selected when nothing is picked.
2. One radio for each value of `MusicGenre`, made in a `foreach` over `Html.GetEnumSelectList<MusicGenre>()`, like in `EnumPick`.
3. All radios use `asp-for="SelectedGenre"`, so they belong together.
4. Each radio needs a unique `id`. Use `genre-all` and `genre-@item.Value`.
5. Use `form-check form-check-inline`, so the radios are in one row.

Two details need care:

- **The value of a radio.** In `EnumPick` the radio has `value="@item.Value"`, which is the number of the enum value. Here, use `value="@item.Text"`, the **name**. The pagination links put the name in the address (`genre=Jazz`) and the page must tick the same radio from it. Both the name and the number can be bound to an enum, but the radio is only ticked when its value is the same text as the property's value, which is the name.
- **The first visit.** With nothing picked, `SelectedGenre` is `null`, and `asp-for` ticks no radio. Tick **All genres** yourself: `checked="@(Model.SelectedGenre is null)"`. When that value is `false`, Razor leaves the attribute out.

<details>
<summary>Solution: the block of radio buttons</summary>

Replace the `<div class="col-md-6 ">` with the `<select>` by:

```razor
                        <div class="col-md-6 text-start">
                            <div class="form-check form-check-inline">
                                <input asp-for="SelectedGenre" class="form-check-input" type="radio" id="genre-all" value="" checked="@(Model.SelectedGenre is null)">
                                <label class="form-check-label" for="genre-all">All genres</label>
                            </div>
                            @foreach (var item in Html.GetEnumSelectList<MusicGenre>())
                            {
                                <div class="form-check form-check-inline">
                                    <input asp-for="SelectedGenre" class="form-check-input" type="radio" id="genre-@item.Value" value="@item.Text">
                                    <label class="form-check-label" for="genre-@item.Value">@item.Text</label>
                                </div>
                            }
                        </div>
```

The rest of the page is unchanged. The page model is unchanged.

</details>

## Step 2: Test

```bash
dotnet build GoodMusic.slnx
cd AppRazor && dotnet run --launch-profile http
```

| Check | Expected |
|---|---|
| Open **Famous groups** | Five radio buttons in a row: **All genres** (ticked), Rock, Blues, Jazz, Metal |
| Tick **Blues** and click **Show** | Only Blues groups, and **Blues** is ticked |
| Click page `2` of the result | The address has `genre=Blues`, **Blues** is still ticked, and you see page 2 |
| Tick **All genres** and click **Show** | All groups, **All genres** ticked |
| Click the label text **Jazz** (not the circle) | The radio is ticked. This works because the label's `for` equals the radio's `id` |
| Look at the page source | Five `<input type="radio" name="SelectedGenre">`, each with its own `id` |

## Step 3: Compare, and commit

The two pickers do the same job with the same page model. Compare them:

| | Drop-down | Radio buttons |
|---|---|---|
| Markup | One `<select>` with options | One `<input>` for each value, with a label |
| Choices visible | Only the selected one, until opened | All at once |
| Suits | Many values | Few values |
| "Nothing picked" | An empty `<option value="">` | A radio with `value=""`, ticked by hand when `null` |
| Value of an option | The number of the enum value (`GetEnumSelectList`'s `Value`) | The name, in this exercise |

```bash
git add AppRazor
git commit -m "Use enum radio buttons instead of a drop-down in AppRazor ListOfGroups"
```

---

## Done when
- [ ] `ListOfGroups` has `SelectedGenre` of the type `MusicGenre?`, instead of the text `SearchFilter`.
- [ ] The picker is filled from the enum with `Html.GetEnumSelectList<MusicGenre>()`, first as a drop-down and then as radio buttons.
- [ ] Picking a genre lists only the groups of that genre, and the pagination links keep the genre (`?pagenr=1&genre=Jazz`).
- [ ] **All genres** shows every group.
- [ ] The selected genre is still shown as selected after a search and when paging.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors.
