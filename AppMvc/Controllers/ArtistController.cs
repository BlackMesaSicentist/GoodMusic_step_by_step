using System.Diagnostics;
using AppMvc.ViewModels;
using AppMvc.SeidoHelpers;
using Microsoft.AspNetCore.Mvc;

using Models.DTO;
using Models.Interfaces;
using Services;
using System.Runtime.Intrinsics.X86;

namespace AppMvc.Controllers
{
    public class ArtistController : Controller
    {
        readonly IArtistsService _artistsService = null;
        readonly ILogger<ArtistController> _logger = null;

        public ArtistController(IArtistsService artistsService, ILogger<ArtistController> logger)
        {
            _artistsService = artistsService;
            _logger = logger;
        }

        public async Task<IActionResult> ListOfArtists(int pagenr)
        {
            //Create the viewModel
            var vm = new ListOfArtists() { ThisPageNr = pagenr};

            //Read one artist to get the total count of artist in the database
            //var _resp = await _artistsService.ReadArtistsAsync(vm.UseSeeds, true, null, 0, 1);
            //vm.Artists =_resp.PageItems;
            //vm.NrOfArtists = _resp.DbItemsCount;

            //Read all artists from the database
            var _resp = await _artistsService.ReadArtistsAsync(vm.UseSeeds, true, null, vm.ThisPageNr, vm.PageSize);
            vm.Artists = _resp.PageItems;
            vm.NrOfArtists = _resp.DbItemsCount;

            //Pagination
            vm.UpdatePagination(_resp.DbItemsCount);

            //Render the view
            return View(vm);
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new Error { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
