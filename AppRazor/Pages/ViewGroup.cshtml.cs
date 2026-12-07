using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using Models.Interfaces;
using Services;
using static AppRazor.Pages.EditGroupModel;

namespace AppRazor.Pages
{
	public class ViewGroupModel : PageModel
    {
        //Just like for WebApi
        readonly IMusicGroupsService _groupService = null;
        readonly ILogger<ViewGroupModel> _logger = null;
        public IMusicGroup MusicGroup  { get; set; }

        public async Task<IActionResult> OnGetAsync(Guid id)
        {
            MusicGroup = (await _groupService.ReadMusicGroupAsync(id, false)).Item;

            return Page();
        }


        //Inject services just like in WebApi
        public ViewGroupModel(IMusicGroupsService groupService, ILogger<ViewGroupModel> logger)
        {
            _groupService = groupService;
            _logger = logger;
        }
    }
}
