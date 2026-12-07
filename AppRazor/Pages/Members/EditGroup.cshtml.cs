using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using AppRazor.SeidoHelpers;
using Newtonsoft.Json;
using Services;
using Models.DTO;
using Models.Interfaces;

namespace AppRazor.Pages
{
    public class EditGroupModel : PageModel
    {
        //Just like for WebApi
        readonly IMusicGroupsService _mg_service = null;
        readonly IAlbumsService _alb_service = null;
        readonly IArtistsService _art_service = null;
        readonly ILogger<EditGroupModel> _logger = null;

        //InputModel (IM) is locally declared classes that contains ONLY the properties of the Model
        //that are bound to the <form> tag
        //EVERY property must be bound to an <input> tag in the <form>
        [BindProperty]
        public MusicGroupIM MusicGroupInput { get; set; }

        //I also use BindProperty to keep between several posts, bound to hidden <input> field
        [BindProperty]
        public string PageHeader { get; set; }

        //Used to populate the dropdown select
        //Notice how it will be populate every time the class is instansiated, i.e. before every get and post
        public List<SelectListItem> GenreItems { set; get; } = new List<SelectListItem>().PopulateSelectList<MusicGenre>();

        //For Validation
        public ModelValidationResult ValidationResult { get; set; } = new ModelValidationResult(false, null, null);

        #region HTTP Requests
        public async Task<IActionResult> OnGetAsync(Guid? id)
        {
            if (id.HasValue)
            {
                //Read a music group from 
                var mg = await _mg_service.ReadMusicGroupAsync(id.Value, false);

                //Populate the InputModel from the music group
                MusicGroupInput = new MusicGroupIM(mg.Item);
                PageHeader = "Edit details of a music group";

            }
            else
            {
                //Create an empty music group
                MusicGroupInput = new MusicGroupIM();
                MusicGroupInput.StatusIM = StatusIM.Inserted;
                MusicGroupInput.Genre = null;

                PageHeader = "Create a new a music group";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostDeleteArtistAsync(Guid artistId)
        {
            //Delete in the database
            await _art_service.DeleteArtistAsync(artistId);

            await ReloadListsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAlbumAsync(Guid albumId)
        {
            //Delete in the database
            await _alb_service.DeleteAlbumAsync(albumId);

            await ReloadListsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostUndoAsync()
        {
            //Reload Music group from Database
            var mg = await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false);

            //Repopulate the InputModel
            MusicGroupInput = new MusicGroupIM(mg.Item);
            
            //Clear ModelState to ensure the page displays the updated values
            ModelState.Clear();
            
            return Page();
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            string[] keys = { "MusicGroupInput.Name",
                              "MusicGroupInput.EstablishedYear",
                              "MusicGroupInput.Genre"};

            if (!ModelState.IsValidPartially(out ModelValidationResult validationResult, keys))
            {
                ValidationResult = validationResult;
                return Page();
            }

            //This is where the music plays
            //First, are we creating a new Music group or editing another
            if (MusicGroupInput.StatusIM == StatusIM.Inserted)
            {
                var newMg = await _mg_service.CreateMusicGroupAsync(MusicGroupInput.CreateCUdto());
                //get the newly created MusicGroupId
                MusicGroupInput.MusicGroupId = newMg.Item.MusicGroupId;
            }

            //Read the music group so it can be updated
            var mg = (await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false)).Item;

            //Update the MusicGroup itself
            mg = MusicGroupInput.UpdateModel(mg);
            await _mg_service.UpdateMusicGroupAsync(new MusicGroupCUdto(mg));

            if (MusicGroupInput.StatusIM == StatusIM.Inserted)
            {
                return RedirectToPage("/ListOfGroups");
            }

            return RedirectToPage("/ViewGroup", new { id = MusicGroupInput.MusicGroupId });
        }
        #endregion

        #region Reload lists
        //Artists and albums are deleted in the database at once. Read them again so the page shows what is left.
        //The other fields of MusicGroupInput (name, genre, year) are kept, they may have unsaved edits.
        private async Task ReloadListsAsync()
        {
            var mg = await _mg_service.ReadMusicGroupAsync(MusicGroupInput.MusicGroupId, false);
            MusicGroupInput.Artists = mg.Item.Artists?.Select(a => new ArtistIM(a)).ToList() ?? new List<ArtistIM>();
            MusicGroupInput.Albums = mg.Item.Albums?.Select(a => new AlbumIM(a)).ToList() ?? new List<AlbumIM>();
        }
        #endregion

        #region Constructors
        //Inject services just like in WebApi
        public EditGroupModel(IMusicGroupsService mg_service, IAlbumsService alb_service,
                              IArtistsService art_service, ILogger<EditGroupModel> logger)
        {
            _mg_service = mg_service;
            _alb_service = alb_service;
            _art_service = art_service;
            _logger = logger;
        }
        #endregion

        #region Input Model
        //InputModel (IM) is locally declared classes that contains ONLY the properties of the Model
        //that are bound to the <form> tag
        //EVERY property must be bound to an <input> tag in the <form>
        //These classes are in center of ModelBinding and Validation
        public enum StatusIM { Unknown, Unchanged, Inserted }
        //Artists and Albums are only listed, not editable
        public class ArtistIM
        {
            public Guid ArtistId { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }

            public ArtistIM() { }
            public ArtistIM(IArtist model)
            {
                ArtistId = model.ArtistId;
                FirstName = model.FirstName;
                LastName = model.LastName;
            }
        }
        public class AlbumIM
        {
            public Guid AlbumId { get; set; }
            public string AlbumName { get; set; }
            public int ReleaseYear { get; set; }

            public AlbumIM() { }
            public AlbumIM(IAlbum model)
            {
                AlbumId = model.AlbumId;
                AlbumName = model.Name;
                ReleaseYear = model.ReleaseYear;
            }
        }
        public class MusicGroupIM
        {
            public StatusIM StatusIM { get; set; }

            public Guid MusicGroupId { get; set; }

            [Required(ErrorMessage = "You must provide a group name")]
            public string Name { get; set; }

            [YearUpToNow(1900)]
            public int EstablishedYear { get; set; }

            //Made nullable and required to force user to make an active selection when creating new group
            [Required(ErrorMessage = "You must select a music genre")]
            public MusicGenre? Genre { get; set; }

            public List<AlbumIM> Albums { get; set; } = new List<AlbumIM>();
            public List<ArtistIM> Artists { get; set; } = new List<ArtistIM>();

            public MusicGroupIM() {}
            public MusicGroupIM(IMusicGroup model)
            {
                StatusIM = StatusIM.Unchanged;
                MusicGroupId = model.MusicGroupId;
                Name = model.Name;
                EstablishedYear = model.EstablishedYear;
                Genre = model.Genre;

                Albums = model.Albums?.Select(m => new AlbumIM(m)).ToList();
                Artists = model.Artists?.Select(m => new ArtistIM(m)).ToList();
            }

            //to update the model in database
            public IMusicGroup UpdateModel(IMusicGroup model)
            {
                model.Name = this.Name;
                model.EstablishedYear = this.EstablishedYear;
                model.Genre = this.Genre.Value;
                return model;
            }

            //to create new music group in the database
            public MusicGroupCUdto CreateCUdto () => new (){
                
                MusicGroupId = null,
                Name = this.Name,
                EstablishedYear = this.EstablishedYear,
                Genre = this.Genre.Value
            };
        }
        #endregion
    }
}
