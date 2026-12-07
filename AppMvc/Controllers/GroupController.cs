using System.Diagnostics;
using AppMvc.ViewModels;
using AppMvc.SeidoHelpers;
using Microsoft.AspNetCore.Mvc;

using Models.DTO;
using Models.Interfaces;
using Services;

// For more information on enabling MVC for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace AppMvc.Controllers;

public class GroupController : Controller
{
    //Just like for WebApi
    readonly IMusicGroupsService _mg_service = null;
    readonly IAlbumsService _alb_service = null;
    readonly IArtistsService _art_service = null;
    readonly ILogger<GroupController> _logger = null;

    //Inject services just like in WebApi
    public GroupController(IMusicGroupsService mg_service, IAlbumsService alb_service, IArtistsService art_service, ILogger<GroupController> logger)
    {
        _mg_service = mg_service;
        _alb_service = alb_service;
        _art_service = art_service;
        _logger = logger;
    }

    #region ListOfGroups handling
    public async Task<IActionResult> ListOfGroups(int pagenr, string search)
    {
        //Create the viewModel
        var vm = new ListOfGroups() { ThisPageNr = pagenr, SearchFilter = search };

        //Use the Service
        var _resp = await _mg_service.ReadMusicGroupsAsync(vm.UseSeeds, false, vm.SearchFilter, vm.ThisPageNr, vm.PageSize);
        vm.MusicGroups = _resp.PageItems;
        vm.NrOfGroups = _resp.DbItemsCount;

        //Pagination
        vm.UpdatePagination(_resp.DbItemsCount);

        //Render the View
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteGroup(Guid groupId, int pagenr, ListOfGroups vm)
    {
        //Use the Service
        await _mg_service.DeleteMusicGroupAsync(groupId);

        //Count what is left, so we never redirect to a page that no longer exists
        //(e.g. after deleting the only item on the last page)
        var _resp = await _mg_service.ReadMusicGroupsAsync(vm.UseSeeds, false, vm.SearchFilter, 0, 1);
        int lastPageNr = Math.Max(0, (int)Math.Ceiling((double)_resp.DbItemsCount / vm.PageSize) - 1);
        pagenr = Math.Clamp(pagenr, 0, lastPageNr);

        //Post/Redirect/Get: a refresh of the browser will not post the delete again,
        //and the user stays on the same page of the (filtered) list
        return RedirectToAction(nameof(ListOfGroups), new { pagenr, search = vm.SearchFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SearchGroup(ListOfGroups vm)
    {
        //Use the Service
        var _resp = await _mg_service.ReadMusicGroupsAsync(vm.UseSeeds, false, vm.SearchFilter, vm.ThisPageNr, vm.PageSize);
        vm.MusicGroups = _resp.PageItems;
        vm.NrOfGroups = _resp.DbItemsCount;

        //Pagination
        vm.UpdatePagination(_resp.DbItemsCount);

        //Render the View
        return View("ListOfGroups", vm);
    }
    #endregion

    #region ViewGroup handling
    public async Task<IActionResult> ViewGroup(Guid id) 
    {
        Guid _groupId = id;
        //Guid _groupId = Guid.Parse(Request.Query["id"]);   //an alternative

        //use the Service
        var mg = await _mg_service.ReadMusicGroupAsync(_groupId, false);

        //Create the viewModel
        var vm = new ViewGroup() { MusicGroup = mg.Item };

        //Render the View
        return View(vm);
    }
    #endregion

    #region EditGroup Handling
    public async Task<IActionResult> EditGroup(Guid? id)
    {
        Guid? _groupId = id;
        if (_groupId.HasValue)
        {
            //Read a music group from 
            var mg = await _mg_service.ReadMusicGroupAsync(_groupId.Value, false);

            //Populate the InputModel from the music group
            //Create the viewModel
            var vm = new EditGroup()
            {
                MusicGroupInput = new EditGroup.MusicGroupIM(mg.Item),
                PageHeader = "Edit details of a music group"
            };


            return View(vm);
        }
        else
        {
            //Create an empty music group
            //Create the viewModel
            var vm = new EditGroup()
            {
                MusicGroupInput = new EditGroup.MusicGroupIM(),
                PageHeader = "Create a new a music group"
            };
            vm.MusicGroupInput.StatusIM = ViewModels.EditGroup.StatusIM.Inserted;
            vm.MusicGroupInput.Genre = null;

            return View(vm);
        }


    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteArtist(Guid artistId, EditGroup vm)
    {
        //Delete in the database
        await _art_service.DeleteArtistAsync(artistId);

        await ReloadListsAsync(vm);
        return View("EditGroup", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAlbum(Guid albumId, EditGroup vm)
    {
        //Delete in the database
        await _alb_service.DeleteAlbumAsync(albumId);

        await ReloadListsAsync(vm);
        return View("EditGroup", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Undo(EditGroup vm)
    {
        //Reload Music group from Database
        var mg = await _mg_service.ReadMusicGroupAsync(vm.MusicGroupInput.MusicGroupId, false);

        //Repopulate the InputModel
        vm.MusicGroupInput = new EditGroup.MusicGroupIM(mg.Item);

        //Clear ModelState to ensure the page displays the updated values
        ModelState.Clear();
        
        return View("EditGroup", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(EditGroup vm)
    {
        string[] keys = { "MusicGroupInput.Name",
                            "MusicGroupInput.EstablishedYear",
                            "MusicGroupInput.Genre"};

        if (!ModelState.IsValidPartially(out ModelValidationResult validationResult, keys))
        {
            vm.ValidationResult = validationResult;
            return View("EditGroup", vm);
        }

        //This is where the music plays
        //First, are we creating a new Music group or editing another
        if (vm.MusicGroupInput.StatusIM == ViewModels.EditGroup.StatusIM.Inserted)
        {
            var newMg = await _mg_service.CreateMusicGroupAsync(vm.MusicGroupInput.CreateCUdto());
            //get the newly created MusicGroupId
            vm.MusicGroupInput.MusicGroupId = newMg.Item.MusicGroupId;
        }

        //Read the music group so it can be updated
        var mg = (await _mg_service.ReadMusicGroupAsync(vm.MusicGroupInput.MusicGroupId, false)).Item;

        //Update the MusicGroup itself
        mg = vm.MusicGroupInput.UpdateModel(mg);
        await _mg_service.UpdateMusicGroupAsync(new MusicGroupCUdto(mg));

        if (vm.MusicGroupInput.StatusIM == ViewModels.EditGroup.StatusIM.Inserted)
        {
            return RedirectToAction("ListOfGroups");
        }

        return RedirectToAction("ViewGroup", new { id = vm.MusicGroupInput.MusicGroupId });
    }
    #endregion

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new Error { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    #region Reload lists
    //Artists and albums are deleted in the database at once. Read them again so the page shows what is left.
    //The other fields of MusicGroupInput (name, genre, year) are kept, they may have unsaved edits.
    private async Task ReloadListsAsync(EditGroup vm)
    {
        var mg = await _mg_service.ReadMusicGroupAsync(vm.MusicGroupInput.MusicGroupId, false);
        vm.MusicGroupInput.Artists = mg.Item.Artists?.Select(a => new EditGroup.ArtistIM(a)).ToList() ?? new List<EditGroup.ArtistIM>();
        vm.MusicGroupInput.Albums = mg.Item.Albums?.Select(a => new EditGroup.AlbumIM(a)).ToList() ?? new List<EditGroup.AlbumIM>();
    }
    #endregion
}

