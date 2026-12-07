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

        //Selection
        public List<IMusicGroup> SelectedGroups { get; set; } = new();
        [BindProperty]
        public Dictionary<Guid, bool> CheckedGroups { get; set; } = new();

        //will execute on a Get request
        public async Task<IActionResult> OnGetAsync(int pagenr, string search)
        {   
            ThisPageNr = pagenr;
            SearchFilter = search;

            await ReadPagesSync();
            SetChecked(new List<Guid>());

            return Page();
        }

        private async Task ReadPagesSync()
        {
            //Use the Service
            var resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, SearchFilter, ThisPageNr, PageSize);
            MusicGroups = resp.PageItems;
            NrOfGroups = resp.DbItemsCount;

            //Pagination
            UpdatePagination(resp.DbItemsCount);
        }

        private void UpdatePagination(int nrOfItems)
        {
            //Pagination
            NrOfPages = (int)Math.Ceiling((double)nrOfItems / PageSize);
            PrevPageNr = Math.Max(0, ThisPageNr - 1);
            NextPageNr = Math.Min(NrOfPages - 1, ThisPageNr + 1);
            NrVisiblePages = Math.Min(10, NrOfPages);
        }

        private void SetChecked(List<Guid> checkedIds)
        {
            //One entry for every group on page
            CheckedGroups = MusicGroups.ToDictionary(g => g.MusicGroupId, g => checkedIds.Contains(g.MusicGroupId));

            //The tag helpers show posted values before model values, so forget the posted ones
            ModelState.Clear();
        }

        public async Task<IActionResult> OnPostSearchAsync()
        {
            await ReadPagesSync();
            SetChecked(new List<Guid>());

            //Page is rendered as the postback is part of the form tag
            return Page();
        }

        public async Task<IActionResult> OnPostShowSelectedAsync(int pagenr)
        {
            //The ids of the ticketed groups. Only the key is needed, not the position in the list
            var checkedIds = CheckedGroups.Where(c => c.Value).Select(c => c.Key).ToList();

            //Read the same page again
            ThisPageNr = pagenr;
            await ReadPagesSync();

            //Keep the groups ticked, and find the ticked groups on the page
            SetChecked(checkedIds);
            SelectedGroups = MusicGroups.Where(g => checkedIds.Contains(g.MusicGroupId)).ToList();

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
