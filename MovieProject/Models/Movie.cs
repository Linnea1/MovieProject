namespace MovieProject.Models
{
    public class Movie
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Director { get; set; }
        public int ReleaseYear { get; set; }
        public int rating;
        public string Description { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public string coverImageUrl { get; set; }

    }
}
