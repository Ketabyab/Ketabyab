// 📌 Scroll to top function (بیرون از DOMContentLoaded)
function scrollToTop() {
    window.scrollTo({ top: 0, behavior: "smooth" });
}

// 📌 Scroll carousel (بیرون از DOMContentLoaded)
// جدید ترین کتاب ها
function scrollCarousel(direction) {
    const container = document.getElementById("bookCards");
    if (container) {
        const card = container.querySelector(".card");
        if (card) {
            const cardWidth = card.offsetWidth + 16;
            container.scrollLeft += direction * cardWidth * 2;
        }
    }
}
// کتاب های محبوب
function scrollCarouselForPopular(direction) {
    const containers = document.getElementById("PopularBookCards");
    if (containers) {
        const card = containers.querySelector(".card");
        if (card) {
            const cardWidth = card.offsetWidth + 16;
            containers.scrollLeft += direction * cardWidth * 2;
        }
    }
}
// نویسندگان محبوب
function authorsScrollCarousel(direction) {
    const containers = document.getElementById("popularAuthors");
    if (containers) {
        const card = containers.children[0]; // اولین کارت را بگیر
        if (card) {
            const cardWidth = card.offsetWidth + 16; // فاصله me-3 را هم در نظر بگیر
            containers.scrollLeft += direction * cardWidth * 2; // حرکت دو کارت در هر کلیک
        }
    }
}

document.addEventListener("DOMContentLoaded", function () {
    //🔍 فرم جستجو
    const form = document.getElementById("searchForm");
    const input = document.getElementById("searchInput");

    form?.addEventListener("submit", function (event) {
        // اگه کادر خالیه، فقط نمایش رو تغییر بده و نفرست
        if (input.value.trim() === "") {
            event.preventDefault();
            input.classList.toggle("show");
        }
    });




    // 📚 اسلایدر تعداد صفحات
    const slider = document.getElementById("pageSlider");
    const minVal = document.getElementById("minPageVal");
    const maxVal = document.getElementById("maxPageVal");

    if (slider && typeof noUiSlider !== "undefined") {
        try {
            noUiSlider.create(slider, {
                start: [100, 800],
                connect: true,
                range: {
                    min: 20,
                    max: 2000,
                },
                step: 10,
                direction: "ltr",
            });

            slider.noUiSlider.on("update", function (values) {
                minVal.textContent = Math.round(values[0]);
                maxVal.textContent = Math.round(values[1]);
            });
        } catch (error) {
            console.error("خطا در ایجاد noUiSlider:", error);
        }
    } else {
        console.warn("noUiSlider تعریف نشده یا slider پیدا نشد.");
    }

});

