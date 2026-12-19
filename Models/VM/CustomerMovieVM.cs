namespace ASP_NET_Tp.Models.VM
{
    public class CustomerMovieVM
    {
        public Movie Movie { get; set; } = new Movie();
        public List<Customer> Customers { get; set; } = new List<Customer>();
    }
}
