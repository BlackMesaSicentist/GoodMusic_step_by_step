using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Models.DTO;
using Models.Interfaces;
using Services;
using System.ComponentModel.DataAnnotations;

namespace AppRazor.Pages
{
    public class EditArtistModel : PageModel
    {
        readonly ILogger<EditArtistModel> _logger = null;
        readonly IArtistsService _art_service = null;

        public Guid MusicGroupId { get; set; }
        public bool IsNew { get; set; }

        [BindProperty]
        public ArtistIM ArtistInput { get; set; }

        #region HTTP Requests
        public async Task<IActionResult> OnGetAsync(Guid musicGroupId, Guid? artistId)
        {
            if (musicGroupId == Guid.Empty) return (BadRequest("musicGroupId is requierd"));

            MusicGroupId = musicGroupId;
            IsNew = !artistId.HasValue;

            if (IsNew)
            {
                ArtistInput = new ArtistIM();
            }
            else
            {
                var artist = await _art_service.ReadArtistAsync(artistId.Value, false);
                ArtistInput = new ArtistIM(artist.Item);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(Guid musicGroupId, Guid? artistId)
        {
            if (musicGroupId == Guid.Empty) return (BadRequest("musicGroupId is requierd"));

            MusicGroupId = musicGroupId;
            IsNew = !artistId.HasValue;

            if (ArtistInput.BirthDay > DateTime.Today)
            {
                ModelState.AddModelError("ArtistInput.BirthDay", "The birthday cannot be inte the future");
            }

            if (!ModelState.IsValid) return Page();

            if (IsNew)
            {
                var artist = await _art_service.CreateArtistAsync(ArtistInput.CreateCUdto(MusicGroupId));
            }
            else
            {
                var artist = (await _art_service.ReadArtistAsync(artistId.Value, false)).Item;

                artist = ArtistInput.UpdateModel(artist);
                await _art_service.UpdateArtistAsync(new ArtistCUdto(artist));
            }

            return RedirectToPage("/Members/EditGroup", new { id = MusicGroupId });
        }
        #endregion

        public EditArtistModel(ILogger<EditArtistModel> logger, IArtistsService service)
        {
            _logger = logger;
            _art_service = service;
        }

        public class ArtistIM
        {
            public Guid ArtistId { get; set; }
            [Required(ErrorMessage ="First Name Required")]
            public string FirstName { get; set; }
            [Required(ErrorMessage = "Last Name Required")]
            public string LastName { get; set; }
            public DateTime? BirthDay { get; set; }

            public ArtistIM() { }
            public ArtistIM(IArtist model)
            {
                FirstName = model.FirstName;
                LastName = model.LastName;
                BirthDay = model.BirthDay;
            }
            
            public IArtist UpdateModel(IArtist model)
            {
                model.FirstName = FirstName;
                model.LastName = LastName;
                model.BirthDay = BirthDay;

                return model;
            }

            public ArtistCUdto CreateCUdto(Guid musicGroupId) => new()
            {
                ArtistId = null,
                FirstName = FirstName,
                LastName = LastName,
                BirthDay = BirthDay,
                MusicGroupsId = new List<Guid> { musicGroupId }
            };
        }
    }
}
