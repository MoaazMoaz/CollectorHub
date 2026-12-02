document.addEventListener("DOMContentLoaded", function () {
    const page =
        document.querySelector(".app-page") ||
        document.querySelector(".main-dashboard-page");

    if (!page) {
        return;
    }

    page.classList.add("page-enter");

    requestAnimationFrame(function () {
        page.classList.remove("page-enter");
        page.classList.add("page-enter-active");
    });

    const links = document.querySelectorAll("a[href]");

    links.forEach(function (link) {
        const href = link.getAttribute("href");

        if (
            !href ||
            href.startsWith("#") ||
            href.startsWith("http") ||
            href.startsWith("mailto:") ||
            href.startsWith("tel:") ||
            link.target === "_blank" ||
            link.hasAttribute("download")
        ) {
            return;
        }

        link.addEventListener("click", function (event) {
            event.preventDefault();

            page.classList.add("page-exit");

            setTimeout(function () {
                window.location.href = href;
            }, 160);
        });
    });
});