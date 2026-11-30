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


        public ListOfArtistsModel(IArtistsService service, ILogger<ListOfArtistsModel> logger)
        {
            _service = service;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync(int pagenr, string search)
        {
            ThisPageNr = pagenr;
            SearchFilter = search;

            var _resp = await _service.ReadArtistsAsync(UseSeeds, true, SearchFilter, ThisPageNr, PageSize);
            Artists = _resp.PageItems;
            NrOfArtists = _resp.DbItemsCount;

            UpdatePagination(_resp.DbItemsCount);

            return Page();
        }

        public async Task<IActionResult> OnPostSearchAsync()
        {
            var _resp = await _service.ReadArtistsAsync(UseSeeds, true, SearchFilter, ThisPageNr, PageSize);
            Artists = _resp.PageItems;
            NrOfArtists = _resp.DbItemsCount;

            UpdatePagination(_resp.DbItemsCount);

            return Page();
        }

        private void UpdatePagination(int nrOfItems)
        {
            //Pagination
            NrOfPages = (int)Math.Ceiling((double)nrOfItems / PageSize);
            PrevPageNr = Math.Max(0, ThisPageNr - 1);
            NextPageNr = Math.Min(NrOfPages -1, ThisPageNr + 1);
            NrVisiblePages = Math.Min(10, NrOfPages);
        }
    }
}
