using Ketabyab.Models;
using Ketabyab.Models.Entities;
using System.Collections.Generic;

namespace Ketabyab.Models
{
    public class HomeViewModel
    {
        public List<Book> LatestBooks { get; set; }
        public List<Book> RandomBooks { get; set; }
    }
}
