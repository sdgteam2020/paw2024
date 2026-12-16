$(function () {

    "use strict";

    // ==========================================
    // 01. COMMON VARIABLES
    // ==========================================

    const $wrapper = $(".wrapper");
    const $sidebar = $(".sidebar-wrapper");
    const $sidebarMenu = $(".sidebar-menu");
    const $html = $("html");

    const desktopBreakpoint = 1024;
    const submenuCloseDelay = 250;

    let submenuTimer = null;
    let $activeSubmenu = null;
    let $activeMenuItem = null;
    let originalSubmenuStyle = null;


    // ==========================================
    // 02. CHECK COLLAPSED SIDEBAR
    // ==========================================

    function isSidebarCollapsed() {

        return $wrapper.hasClass("toggled") &&
            window.innerWidth > desktopBreakpoint;

    }


    // ==========================================
    // 03. AUTOMATIC MENU TITLES
    // ==========================================

    function initializeMenuTitles() {

        $sidebarMenu.find("a").each(function () {

            const $link = $(this);

            let title = $link
                .find(".icon-name")
                .first()
                .text()
                .trim();

            // Get submenu text

            if (!title) {

                title = $link.clone()
                    .children()
                    .remove()
                    .end()
                    .text()
                    .trim();

            }

            // Remove unnecessary whitespace

            title = title.replace(/\s+/g, " ");

            if (title) {

                $link.attr({
                    "title": title,
                    "aria-label": title
                });

                // Prevent duplicate titles

                $link.find("i").removeAttr("title");

            }

        });

        // Submenu accessibility

        $sidebarMenu.find(".menu-items > a").attr({
            "aria-expanded": "false"
        });

    }


    // ==========================================
    // 04. UPDATE TOGGLE BUTTON
    // ==========================================

    function updateSidebarToggle() {

        const isCollapsed = isSidebarCollapsed();

        const isMobile = window.innerWidth <= desktopBreakpoint;

        const isExpanded = isMobile
            ? $wrapper.hasClass("toggled")
            : !isCollapsed;

        $(".toggle-icon, .nav-toggle-icon").attr({

            "aria-expanded": String(isExpanded),

            "title": isExpanded
                ? "Minimize Sidebar"
                : "Expand Sidebar",

            "aria-label": isExpanded
                ? "Minimize Sidebar"
                : "Expand Sidebar"

        });

    }


    // ==========================================
    // 05. CLEAR SUBMENU TIMER
    // ==========================================

    function clearSubmenuTimer() {

        if (submenuTimer !== null) {

            clearTimeout(submenuTimer);

            submenuTimer = null;

        }

    }


    // ==========================================
    // 06. CLOSE FLOATING SUBMENU
    // ==========================================

    function closeFloatingSubmenu() {

        clearSubmenuTimer();

        if ($activeSubmenu && $activeMenuItem) {

            // Remove temporary heading
            $activeSubmenu.children(".paw-floating-title").remove();

            // Remove floating class
            $activeSubmenu.removeClass("paw-floating-submenu");

            // Return submenu to its original parent
            $activeMenuItem.append($activeSubmenu);

            // Restore original inline styles
            if (originalSubmenuStyle == null) {

                $activeSubmenu.removeAttr("style");

            } else {

                $activeSubmenu.attr("style", originalSubmenuStyle);

            }

            // Clear temporary positioning
            $activeSubmenu.css({
                "top": "",
                "left": "",
                "right": "",
                "bottom": "",
                "position": "",
                "transform": ""
            });

            // Remove temporary parent state
            $activeMenuItem.removeClass("paw-menu-hovered");

            $activeMenuItem.children("a")
                .attr("aria-expanded", "false");
        }

        $activeSubmenu = null;
        $activeMenuItem = null;
        originalSubmenuStyle = null;
    }

    function resetSubmenuPosition() {

        $(".sidebar-menu .menu-items").each(function () {

            const $menuItem = $(this);
            const $submenu = $menuItem.children(".submenu");

            $menuItem.removeClass("paw-menu-hovered");

            $submenu.removeClass("paw-floating-submenu");

            $submenu.children(".paw-floating-title").remove();

            $submenu.css({
                "position": "",
                "top": "",
                "left": "",
                "right": "",
                "bottom": "",
                "transform": ""
            });

            $menuItem.children("a")
                .attr("aria-expanded", "false");

        });
    }

    // ==========================================
    // 07. SIDEBAR TOGGLE
    // ==========================================

    function toggleSidebar() {

        // Close any floating submenu
        closeFloatingSubmenu();

        // Reset submenu positioning
        resetSubmenuPosition();

        // Toggle sidebar
        $wrapper.toggleClass("toggled");

        $wrapper.removeClass("sidebar-hovered");

        // Save sidebar state
        if (window.innerWidth > desktopBreakpoint) {

            try {

                localStorage.setItem(
                    "pawSidebarCollapsed",
                    String($wrapper.hasClass("toggled"))
                );

            } catch (error) {

                console.warn("Unable to save sidebar state.", error);

            }
        }

        updateSidebarToggle();
    }
    function restoreSidebarState() {

        if (window.innerWidth > desktopBreakpoint) {

            const isCollapsed =
                localStorage.getItem("pawSidebarCollapsed") === "true";

            $wrapper.toggleClass("toggled", isCollapsed);

            $wrapper.removeClass("sidebar-hovered");

        }

        updateSidebarToggle();
    }

    $(".toggle-icon, .nav-toggle-icon")
        .on("click.pawSidebar", function (e) {

            e.preventDefault();

            toggleSidebar();

        });


    // ==========================================
    // 08. MOBILE SIDEBAR
    // ==========================================

    $(".mobile-menu-button")
        .on("click.pawSidebar", function () {

            closeFloatingSubmenu();

            $wrapper.addClass("toggled");

            $wrapper.removeClass("sidebar-hovered");

            updateSidebarToggle();

        });


    // ==========================================
    // 09. POSITION FLOATING SUBMENU
    // ==========================================

    function positionFloatingSubmenu() {

        if (!$activeSubmenu || !$activeMenuItem) {

            return;

        }

        const menuRect = $activeMenuItem[0]
            .getBoundingClientRect();

        const sidebarRect = $sidebar[0]
            .getBoundingClientRect();

        const submenuHeight = $activeSubmenu.outerHeight();

        const submenuWidth = $activeSubmenu.outerWidth();

        const viewportHeight = window.innerHeight;

        const viewportWidth = window.innerWidth;

        // Default position beside sidebar

        let left = sidebarRect.right;

        let top = menuRect.top;

        // Prevent bottom overflow

        if (top + submenuHeight > viewportHeight - 10) {

            top = viewportHeight - submenuHeight - 10;

        }

        // Prevent right overflow

        if (left + submenuWidth > viewportWidth - 10) {

            left = viewportWidth - submenuWidth - 10;

        }

        top = Math.max(10, top);
        left = Math.max(0, left);

        $activeSubmenu.css({

            left: left + "px",
            top: top + "px"

        });

    }


    // ==========================================
    // 10. OPEN FLOATING SUBMENU
    // ==========================================

    function openFloatingSubmenu($menuItem) {

        if (!isSidebarCollapsed()) {

            return;

        }

        clearSubmenuTimer();

        // Already opened

        if ($activeMenuItem &&
            $activeMenuItem.is($menuItem)) {

            return;

        }

        // Close previously opened submenu

        closeFloatingSubmenu();

        const $submenu = $menuItem.children(".submenu");

        if (!$submenu.length ||
            !$submenu.children("a").length) {

            return;

        }

        const menuTitle = $menuItem
            .children("a")
            .find(".icon-name")
            .text()
            .trim();

        // Store original elements

        $activeMenuItem = $menuItem;
        $activeSubmenu = $submenu;

        originalSubmenuStyle = $submenu.attr("style");

        // Move submenu outside SimpleBar container

        $submenu.appendTo("body");

        $submenu.addClass("paw-floating-submenu");

        // Add submenu heading

        $("<div>", {

            class: "paw-floating-title",
            text: menuTitle

        }).prependTo($submenu);

        // Highlight parent menu

        $menuItem.addClass("paw-menu-hovered");

        $menuItem.children("a")
            .attr("aria-expanded", "true");

        // Calculate final position

        positionFloatingSubmenu();

    }


    // ==========================================
    // 11. DELAYED SUBMENU CLOSING
    // ==========================================

    function scheduleSubmenuClose() {

        clearSubmenuTimer();

        submenuTimer = setTimeout(function () {

            if (!$activeSubmenu || !$activeMenuItem) {

                return;

            }

            const isHovered =
                $activeSubmenu.is(":hover") ||
                $activeMenuItem.is(":hover");

            const focusedElement = document.activeElement;

            const hasSubmenuFocus =
                $activeSubmenu[0].contains(focusedElement);

            if (!isHovered && !hasSubmenuFocus) {

                closeFloatingSubmenu();

            }

        }, submenuCloseDelay);

    }


    // ==========================================
    // 12. PARENT MENU HOVER
    // ==========================================

    $sidebarMenu.on(

        "mouseenter.pawSidebar",

        ".menu-items",

        function () {

            openFloatingSubmenu($(this));

        }

    );

    $sidebarMenu.on(

        "mouseleave.pawSidebar",

        ".menu-items",

        function () {

            if (isSidebarCollapsed()) {

                scheduleSubmenuClose();

            }

        }

    );


    // ==========================================
    // 13. FLOATING SUBMENU HOVER
    // ==========================================

    $(document).on(

        "mouseenter.pawSidebar",

        ".paw-floating-submenu",

        function () {

            clearSubmenuTimer();

        }

    );

    $(document).on(

        "mouseleave.pawSidebar",

        ".paw-floating-submenu",

        function () {

            scheduleSubmenuClose();

        }

    );


    // ==========================================
    // 14. CLOSE WHEN HOVERING OTHER MENU ITEMS
    // ==========================================

    $sidebarMenu.on(

        "mouseenter.pawSidebar",

        "> li:not(.menu-items)",

        function () {

            if (isSidebarCollapsed()) {

                closeFloatingSubmenu();

            }

        }

    );


    // ==========================================
    // 15. SUBMENU CLICK HANDLER
    // ==========================================

    // Capture click before existing menu handlers

    if ($sidebarMenu.length) {

        $sidebarMenu[0].addEventListener(

            "click",

            function (e) {

                const trigger = e.target.closest(
                    ".menu-items > a"
                );

                if (!trigger || !isSidebarCollapsed()) {

                    return;

                }

                e.preventDefault();

                e.stopPropagation();

                openFloatingSubmenu($(trigger).parent());

                // Keyboard navigation support

                if (e.detail === 0 && $activeSubmenu) {

                    $activeSubmenu
                        .children("a")
                        .first()
                        .trigger("focus");

                }

            },

            true

        );

    }


    // ==========================================
    // 16. SUBMENU KEYBOARD SUPPORT
    // ==========================================

    $sidebarMenu.on(

        "keydown.pawSidebar",

        ".menu-items > a",

        function (e) {

            if (!isSidebarCollapsed()) {

                return;

            }

            if (e.key === "ArrowRight" ||
                e.key === "ArrowDown" ||
                e.key === " ") {

                e.preventDefault();

                openFloatingSubmenu($(this).parent());

                if ($activeSubmenu) {

                    $activeSubmenu
                        .children("a")
                        .first()
                        .trigger("focus");

                }

            }

        }

    );

    $(document).on(

        "keydown.pawSidebar",

        ".paw-floating-submenu > a",

        function (e) {

            const $links = $activeSubmenu.children("a");

            const currentIndex = $links.index(this);

            if (e.key === "ArrowDown") {

                e.preventDefault();

                $links.eq(
                    (currentIndex + 1) % $links.length
                ).trigger("focus");

            }

            if (e.key === "ArrowUp") {

                e.preventDefault();

                $links.eq(
                    (currentIndex - 1 + $links.length)
                    % $links.length
                ).trigger("focus");

            }

        }

    );


    // ==========================================
    // 17. CLOSE ON OUTSIDE CLICK
    // ==========================================

    $(document).on("click.pawSidebar", function (e) {

        if (!$(e.target).closest(

            ".sidebar-wrapper, .paw-floating-submenu"

        ).length) {

            closeFloatingSubmenu();

        }

    });


    // ==========================================
    // 18. CLOSE WHEN KEYBOARD FOCUS LEAVES
    // ==========================================

    $(document).on("focusin.pawSidebar", function (e) {

        if (!$activeSubmenu || !$activeMenuItem) {

            return;

        }

        const insideSubmenu =
            $activeSubmenu[0].contains(e.target);

        const insideParent =
            $activeMenuItem[0].contains(e.target);

        if (!insideSubmenu && !insideParent) {

            closeFloatingSubmenu();

        }

    });


    // ==========================================
    // 19. CLOSE ON ESCAPE
    // ==========================================

    $(document).on("keydown.pawSidebar", function (e) {

        if (e.key === "Escape" && $activeMenuItem) {

            const $trigger = $activeMenuItem.children("a");

            closeFloatingSubmenu();

            $trigger.trigger("focus");

        }

    });


    // ==========================================
    // 20. WINDOW RESIZE AND SCROLL
    // ==========================================

    $(window).on("resize.pawSidebar", function () {

        closeFloatingSubmenu();

        updateSidebarToggle();

    });

    $(window).on("scroll.pawSidebar", function () {

        closeFloatingSubmenu();

    });

    // Capture scroll events from SimpleBar

    document.addEventListener("scroll", function (e) {

        if ($(e.target).is(
            ".sidebar-wrapper .simplebar-content-wrapper"
        )) {

            closeFloatingSubmenu();

        }

    }, true);


    // ==========================================
    // 21. ACTIVE MENU HIGHLIGHT
    // ==========================================

    function initializeActiveMenu() {

        const currentPath = window.location.pathname
            .replace(/\/+$/, "")
            .toLowerCase();

        $(".metismenu li a").filter(function () {

            const href = $(this).attr("href");

            if (!href ||
                href === "#" ||
                href.startsWith("javascript:")) {

                return false;

            }

            if (this.origin !== window.location.origin) {

                return false;

            }

            const linkPath = this.pathname
                .replace(/\/+$/, "")
                .toLowerCase();

            return linkPath === currentPath;

        }).each(function () {

            $(this).addClass("active");

            $(this).parents("li")
                .addClass("mm-active");

            $(this).parents("ul:not(.metismenu)")
                .addClass("mm-show");

            $(this).closest(".submenu")
                .addClass("mm-show");

        });

    }


    // ==========================================
    // 22. MOBILE FILTER
    // ==========================================

    $(".btn-mobile-filter").on("click", function () {

        $(".filter-sidebar").removeClass("d-none");

    });

    $(".btn-mobile-filter-close").on("click", function () {

        $(".filter-sidebar").addClass("d-none");

    });


    // ==========================================
    // 23. MOBILE SEARCH
    // ==========================================

    $(".mobile-search-button").on("click", function () {

        $(".searchbar").addClass("full-search-bar");

    });

    $(".search-close-icon").on("click", function () {

        $(".searchbar").removeClass("full-search-bar");

    });


    // ==========================================
    // 24. BACK TO TOP
    // ==========================================

    $(window).on("scroll", function () {

        if ($(this).scrollTop() > 300) {

            $(".back-to-top")
                .stop(true, true)
                .fadeIn();

        } else {

            $(".back-to-top")
                .stop(true, true)
                .fadeOut();

        }

    });

    $(".back-to-top").on("click", function (e) {

        e.preventDefault();

        $("html, body").animate({

            scrollTop: 0

        }, 600);

    });


    // ==========================================
    // 25. APPLICATION THEMES
    // ==========================================

    function setTheme(themeName) {

        $html.removeClass(

            "light-theme dark-theme semi-dark"

        );

        $html.addClass(themeName);

    }

    $("#LightTheme").on("click", function () {

        setTheme("light-theme");

    });

    $("#DarkTheme").on("click", function () {

        setTheme("dark-theme");

    });

    $("#SemiDark").on("click", function () {

        setTheme("semi-dark");

    });


    // ==========================================
    // 26. HEADER COLORS
    // ==========================================

    const headerClasses =

        "headercolor1 headercolor2 headercolor3 " +

        "headercolor4 headercolor5 headercolor6 " +

        "headercolor7 headercolor8";

    for (let i = 1; i <= 8; i++) {

        $("#headercolor" + i).on("click", function () {

            $html.removeClass(headerClasses)

                .addClass("color-header headercolor" + i);

        });

    }


    // ==========================================
    // 27. SIDEBAR COLORS
    // ==========================================

    const sidebarClasses =

        "sidebarcolor1 sidebarcolor2 sidebarcolor3 " +

        "sidebarcolor4 sidebarcolor5 sidebarcolor6 " +

        "sidebarcolor7 sidebarcolor8";

    for (let i = 1; i <= 8; i++) {

        $("#sidebarcolor" + i).on("click", function () {

            $html.removeClass(sidebarClasses)

                .addClass("color-sidebar sidebarcolor" + i);

        });

    }


    // ==========================================
    // 28. BOOTSTRAP TOOLTIPS
    // ==========================================

    function initializeTooltips() {

        if (typeof $.fn.tooltip === "function") {

            $('[data-bs-toggle="tooltip"]').tooltip();

        } else if (

            typeof bootstrap !== "undefined" &&
            bootstrap.Tooltip

        ) {

            document.querySelectorAll(

                '[data-bs-toggle="tooltip"]'

            ).forEach(function (element) {

                bootstrap.Tooltip.getOrCreateInstance(
                    element
                );

            });

        }

    }


    // ==========================================
    // 29. INITIALIZE APPLICATION
    // ==========================================

    restoreSidebarState();

    initializeMenuTitles();

    initializeActiveMenu();

    initializeTooltips();

    updateSidebarToggle();

});