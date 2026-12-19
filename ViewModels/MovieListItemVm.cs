namespace ASP_NET_Tp.ViewModels;

public class MovieListItemVm
{
    public string Name { get; set; } = string.Empty;
    public string GenreName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}

public class GenreMovieCountVm
{
    public string GenreName { get; set; } = string.Empty;
    public int MovieCount { get; set; }
}