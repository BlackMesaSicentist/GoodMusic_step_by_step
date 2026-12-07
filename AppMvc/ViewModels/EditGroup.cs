using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

using AppMvc.SeidoHelpers;
using Models.DTO;
using Models.Interfaces;

namespace AppMvc.ViewModels
{
	public class EditGroup
    {
        public MusicGroupIM MusicGroupInput { get; set; }

        //Kept between several posts, bound to a hidden <input> field
        public string PageHeader { get; set; }

        //Used to populate the dropdown select
        //Notice how it will be populate every time the class is instansiated, i.e. before every get and post
        public List<SelectListItem> GenreItems { set; get; } = new List<SelectListItem>().PopulateSelectList<MusicGenre>();

        //For Validation
        public ModelValidationResult ValidationResult { get; set; } = new ModelValidationResult(false, null, null);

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

            public MusicGroupIM() { }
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

