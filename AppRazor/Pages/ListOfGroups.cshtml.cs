using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Models;
using Models.Interfaces;
using Services;

namespace AppRazor.Pages
{
    public enum MusicGenres { Rock, Blues, Jazz, Metal}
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
        //[BindProperty]
        //public string SearchFilter { get; set; } = null;

        [BindProperty]
        public MusicGenres? SelectedGenre1 { get; set; } = null; //drop-down
        //[BindProperty]
        //public MusicGenres? SelectedGenre2 { get; set; } = null; //radio buttons
        //[BindProperty]
        //public List<MusicGenres> SelectedGenre3 { get; set; } = new List<MusicGenres>();

        //will execute on a Get request
        public async Task<IActionResult> OnGetAsync(int pagenr, MusicGenres? genre)
        {   
            ThisPageNr = pagenr;
            SelectedGenre1 = genre;
            //SearchFilter = search;

            //Use the Service
            var resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, SelectedGenre1.ToString(), ThisPageNr, PageSize);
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
            var resp = await _service.ReadMusicGroupsAsync(UseSeeds, false, SelectedGenre1?.ToString(), ThisPageNr, PageSize);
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
