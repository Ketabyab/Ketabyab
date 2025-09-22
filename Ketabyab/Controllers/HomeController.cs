using Ketabyab.Models;
using Ketabyab.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Ketabyab.Controllers
{
    public class HomeController : Controller
    {
        private readonly BookRepository _bookRepository;

        public HomeController(BookRepository bookRepository)
        {
            _bookRepository = bookRepository;
        }

        public IActionResult Index()
        {
            var latestBooks = _bookRepository.GetLatestBooks(10);
            var randomBooks = _bookRepository.GetRandomBooks(10);

            // پاس دادن دوتا لیست به ViewModel
            var model = new HomeViewModel
            {
                LatestBooks = latestBooks,
                RandomBooks = randomBooks
            };

            return View(model);
        }
    }
}



//using Microsoft.AspNetCore.Mvc;

//namespace Ketabyab.Controllers
//{
//    public class HomeController : Controller
//    {
//        public IActionResult Index()
//        {
//            return View();
//        }
//    }
//}
