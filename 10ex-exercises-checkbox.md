# Exercise: Select music groups with checkboxes

In this exercise you add a **checkbox** to every row of the list of music groups (`AppRazor/Pages/ListOfGroups`), and a **Show selected** button that lists the music groups the user has ticked.

The checkboxes are bound to a **dictionary** with the id of the music group as the key. This is the pattern to use when the rows are *not* a plain sequence 0, 1, 2... (a paginated and searchable list is such a list).

## Prerequisites
- You are on branch `10ex-list-search`. `AppRazor` has the paginated, searchable `ListOfGroups` page. The solution builds (`dotnet build GoodMusic.slnx` gives 0 errors).
- The database is running and has seeded data (use the **Seed** page if the list is empty).
- Run AppRazor with `dotnet run --launch-profile http`: `http://localhost:5183`.

> The exercise uses the text search that is on this branch. If you have done the genre-picker exercises on the same page, it works the same way: the search/genre value is only used to read the page again.

---

# Part 0: Study the pattern

Open the study solution `WebAppStudies/AppStudiesRazor/Pages/Studies/Selection/CheckboxList.cshtml.cs` and `CheckboxList.cshtml`. It shows three ways to bind a list of checkboxes. Study them in order.

## 1. A sequential list

```razor
@for (int i = 0; i < Model.Quotes1.Count; i++)
{
    <input asp-for="Quotes1[i].Checked" type="checkbox" />
}
```

The name of each input is built from the **position** `i`: `Quotes1[0].Checked`, `Quotes1[1].Checked`... On a post, the model binder rebuilds the list **only if the positions are 0, 1, 2... without gaps**. A browser does not post an unticked checkbox, so ASP.NET adds a hidden input with the value `false` for each `asp-for` checkbox, which keeps the positions complete.

## 2. A non-sequential list

Here the positions are not 0, 1, 2..., so the position is replaced by an **index you choose** (for example the id of the item), and the model binder is told about it with a hidden `<Name>.Index` input. It works, but the markup is written by hand.

## 3. A non-sequential **dictionary**

```csharp
[BindProperty]
public Dictionary<Guid, FamousQuoteChkd> Quotes3 { get; set; }
```

```razor
@foreach (var item in Model.Quotes3)
{
    <input asp-for="Quotes3[item.Key].Checked" type="checkbox" />
}
```

- The name of each input contains the **key**: `Quotes3[3f2a...].Checked`.
- The binder rebuilds the dictionary from the keys that are posted, in any order and with any gaps. No `.Index` input is needed.
- On the post, the study page takes the ticked items with `Quotes3.Values.Where(q => q.Checked)`.

## What fits `ListOfGroups`

| | Sequential list | Dictionary |
|---|---|---|
| Needs positions 0, 1, 2... | Yes | No |
| Identifies a row by | Its position (which changes with search and page) | Its **id** (`MusicGroupId`, never changes) |
| Fits | A fixed list | A paged, filtered list |

`ListOfGroups` shows one page out of many, and which groups are on the page depends on the search. Position 3 is a different group on each page, but the `MusicGroupId` is always the same. So the **id** is the key.

The study page keeps the whole quote (`QuoteId`, `Quote`, `Author`) in hidden inputs, because it has no database. `ListOfGroups` can read the groups again from the service, so it only needs to know **which ids are ticked**. The dictionary is therefore simply:

```csharp
Dictionary<Guid, bool>   //MusicGroupId -> ticked or not
```

---

# Step 1: The page model

Open `AppRazor/Pages/ListOfGroups.cshtml.cs`. Make these changes:

1. Add `[BindProperty] public Dictionary<Guid, bool> CheckedGroups { get; set; } = new();`.
2. Add `public List<IMusicGroup> SelectedGroups { get; set; } = new();` (not bound, it is only for showing the result).
3. Move the read and the pagination into a private method `ReadPageAsync()`, used by all handlers.
4. After every read, fill `CheckedGroups` with **one entry for every group on the page** (`MusicGroupId` and `false` or `true`). The page needs an entry for every row, as `asp-for="CheckedGroups[item.MusicGroupId]"` looks the key up.
5. Add the handler `OnPostShowSelectedAsync(int pagenr)`:
   - Collect the ids that are `true` in the posted `CheckedGroups`.
   - Read **the same page** again, with the `pagenr` that the page posts.
   - Set `SelectedGroups` to the groups of the page whose id was ticked, and keep them ticked in `CheckedGroups`.

> **Gotcha: `ModelState`.** The tag helpers show the **posted** value of an input before the value in the model. After a post, an update of `CheckedGroups` in the page model is therefore ignored for the keys that were posted, and the old ticks stay. Call `ModelState.Clear()` after you have set `CheckedGroups`, so the page shows what the model says. It is needed in the `Search` handler: without it, a group that was ticked stays ticked when the search shows it again.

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

        //ModelBinding for the form
        [BindProperty]
        public string SearchFilter { get; set; } = null;

        //Checkbox selection. The key is the MusicGroupId, the value tells if the group is ticked
        [BindProperty]
        public Dictionary<Guid, bool> CheckedGroups { get; set; } = new();

        //The groups that were ticked when "Show selected" was clicked
        public List<IMusicGroup> SelectedGroups { get; set; } = new();

        //will execute on a Get request
        public async Task<IActionResult> OnGetAsync(int pagenr, string search)
        {   
            ThisPageNr = pagenr;
            SearchFilter = search;

            await ReadPageAsync();
            SetChecked(new List<Guid>());

            return Page();
        }

        public async Task<IActionResult> OnPostSearchAsync()
        {
            await ReadPageAsync();

            //A new search starts without any ticked groups
            SetChecked(new List<Guid>());

            //Page is rendered as the postback is part of the form tag
            return Page();
        }

        public async Task<IActionResult> OnPostShowSelectedAsync(int pagenr)
        {
            //The ids of the ticked groups. Only the key is needed, not the position in the list
            var checkedIds = CheckedGroups.Where(c => c.Value).Select(c => c.Key).ToList();

            //Read the same page again
            ThisPageNr = pagenr;
            await ReadPageAsync();

            //Keep the groups ticked, and find the ticked groups on the page
            SetChecked(checkedIds);
            SelectedGroups = MusicGroups.Where(g => checkedIds.Contains(g.MusicGroupId)).ToList();

            return Page();
        }

        private async Task ReadPageAsync()
        {
            //Use the Service
            var resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, SearchFilter, ThisPageNr, PageSize);
            MusicGroups = resp.PageItems;
            NrOfGroups = resp.DbItemsCount;

            //Pagination
            UpdatePagination(resp.DbItemsCount);
        }

        private void SetChecked(List<Guid> checkedIds)
        {
            //One entry for every group on the page
            CheckedGroups = MusicGroups.ToDictionary(g => g.MusicGroupId, g => checkedIds.Contains(g.MusicGroupId));

            //The tag helpers show posted values before model values, so forget the posted ones
            ModelState.Clear();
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
        public ListOfGroupsModel(IMusicGroupsService service, ILogger<ListOfGroupsModel> logger)
        {
            _service = service;
            _logger = logger;
        }
    }
}
```

</details>

---

# Step 2: The page

Open `AppRazor/Pages/ListOfGroups.cshtml`. Make these changes:

1. Add a hidden input `pagenr` with the value `@Model.ThisPageNr` in the form. The post must tell the handler which page the user is on (`ThisPageNr` is not posted).
2. Make the header and the rows two columns: the name (`col-md-10`) and the checkbox (`col-md-2`). Put the **Show selected** button, with `asp-page-handler="ShowSelected"`, in the header of the second column.
3. In each row, add `<input asp-for="CheckedGroups[item.MusicGroupId]" class="form-check-input" />`.
4. After the `</form>`, show the list `Model.SelectedGroups` (name, genre and year) when it has any items.

<details>
<summary>Solution: <code>AppRazor/Pages/ListOfGroups.cshtml</code></summary>

**File: `AppRazor/Pages/ListOfGroups.cshtml`**
```razor
@page
@model ListOfGroupsModel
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
                    <!-- This is where selected item id will be stored -->
                    <input type="hidden" name="groupId" data-seido-selected-item-id-target />

                    <!-- The page the user is on, so the same page is shown again after the post -->
                    <input type="hidden" name="pagenr" value="@Model.ThisPageNr" />

                    <div class="col-md-10 themed-grid-head-col">Group Name</div>
                    <div class="col-md-2 themed-grid-head-col">
                        <button asp-page-handler="ShowSelected" class="btn btn-success btn-sm" type="submit">Show selected</button>
                    </div>
                </div>

                <div class="row mb-2 text-center">

                        @if (Model.MusicGroups is not null)
                        {
                            @foreach (var item in Model.MusicGroups)
                            {
                                <div class="col-md-10 themed-grid-col">
                                    <a asp-page="/ViewGroup" asp-route-id="@item.MusicGroupId">
                                        @item.Name
                                    </a>
                                </div>
                                <div class="col-md-2 themed-grid-col">
                                    <!-- The key of the dictionary is the id of the group, not its position in the list -->
                                    <input asp-for="CheckedGroups[item.MusicGroupId]" class="form-check-input" />
                                </div>
                            }
                            <nav aria-label="Standard pagination example">
                                <ul class="pagination">
                                    <li class="page-item">
                                        <a class="page-link" asp-page="/ListOfGroups" asp-route-pagenr="@Model.PrevPageNr" asp-route-search="@Model.SearchFilter" aria-label="Previous">
                                            <span aria-hidden="true">&laquo;</span>
                                        </a>
                                    </li>
                                    @for (int i = 0; i < Model.NrVisiblePages; i++)
                                    {
                                        <li class="page-item">
                                            <a class="page-link" asp-page="/ListOfGroups" asp-route-pagenr="@i" asp-route-search="@Model.SearchFilter">@(i + 1)</a>
                                        </li>

                                    }
                                    <li class="page-item">
                                        <a class="page-link" asp-page="/ListOfGroups" asp-route-pagenr="@Model.NextPageNr" asp-route-search="@Model.SearchFilter" aria-label="Next">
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

    @if (Model.SelectedGroups.Count > 0)
    {
        <div class="row mb-2 text-center">
            <div class="col-md-12 themed-grid-head-col">Selected music groups</div>
        </div>
        @foreach (var item in Model.SelectedGroups)
        {
            <div class="row mb-2 text-center">
                <div class="col-md-6 themed-grid-col">@item.Name</div>
                <div class="col-md-3 themed-grid-col">@item.Genre</div>
                <div class="col-md-3 themed-grid-col">@item.EstablishedYear</div>
            </div>
        }
    }
</div>
```

</details>

---

# Step 3: Test

Run AppRazor and open **Famous groups**.

| Check | Expected |
|---|---|
| Open the page | A checkbox for each of the 10 groups, none ticked |
| Tick two groups and click **Show selected** | A list **Selected music groups** with those two groups. The two checkboxes are still ticked and you are still on the same page |
| Go to page `2`, tick one group and click **Show selected** | That group is listed, and you stay on page 2 |
| Click a page number after ticking | The page changes and **the ticks are gone** (the pagination links are `GET` requests, so nothing is posted). This is the limitation of the exercise |
| Type `rock` in the search, tick one group and click **Show selected** | The group is listed, and the search text and the search result are kept |
| Tick a group, then click **Search** | No group is ticked after the search |
| Look at the page source | The checkbox names are `CheckedGroups[<guid>]`, not `CheckedGroups[0]`. Each ticked checkbox is posted together with a hidden `false` for the same name |
| Remove `ModelState.Clear()` in `SetChecked`, repeat the **Search** test, then add it back | Without it, the group that was ticked stays ticked after the search |

> **Why are the ticks lost when paging?** A link makes a new `GET` request, and a `GET` request does not carry the form. Keeping the ticks over several pages needs the ticked ids to be kept somewhere else (a hidden input, the session or the database). That is outside this exercise.

# Step 4: Commit

```bash
git add AppRazor
git commit -m "Add checkbox selection to the list of music groups in AppRazor"
```

---

## Done when
- [ ] `ListOfGroups` has `[BindProperty] Dictionary<Guid, bool> CheckedGroups`, with the `MusicGroupId` as the key.
- [ ] Every row has a checkbox with `asp-for="CheckedGroups[item.MusicGroupId]"`.
- [ ] **Show selected** lists the ticked groups of the current page, keeps them ticked, and stays on the same page and search.
- [ ] A new search starts without ticked groups (`ModelState.Clear()`).
- [ ] You can explain why a dictionary keyed by id is used for a paged, filtered list, instead of a list indexed by position.
- [ ] `dotnet build GoodMusic.slnx` gives 0 errors.
