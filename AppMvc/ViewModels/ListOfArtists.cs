using Models.Interfaces;

namespace AppMvc.ViewModels
{
    public class ListOfArtists
    {
        public bool UseSeeds { get; set; } = true;
        public List<IArtist> Artists { get; set; }
        public int NrOfArtists { get; set; }
    }
}
