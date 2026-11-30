using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Models.Interfaces;
using Services;

namespace AppRazor.Pages
{
    public class ViewArtistModel : PageModel
    {
        readonly IArtistsService _service = null;
        readonly ILogger<ViewArtistModel> _logger = null;

        public IArtist Artist { get; set; }

        public ViewArtistModel(IArtistsService service, ILogger<ViewArtistModel> logger)
        {
            _service = service;
            _logger = logger;
        }

        public async Task<IActionResult> OnGetAsync(Guid id)
        {
            Artist = (await _service.ReadArtistAsync(id, false)).Item;

            return Page();
        }
    }
}
