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

        public ListOfArtistsModel(IArtistsService service, ILogger<ListOfArtistsModel> logger)
        {
            _service = service;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            //Single
            var _resp = await _service.ReadArtistsAsync(UseSeeds, true, null, 0, 1);
            Artists = _resp.PageItems;
            NrOfArtists = _resp.DbItemsCount;

            //Multi
            _resp = await _service.ReadArtistsAsync(UseSeeds, true, null, 0, NrOfArtists);
            Artists = _resp.PageItems;
            NrOfArtists = _resp.DbItemsCount;

            return Page();
        }
    }
}
