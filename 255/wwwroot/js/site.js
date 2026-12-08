// DSMNETWORK — small enhancements for the public website. Everything works without JavaScript.
(function () {
    'use strict';

    // Subtle border/shadow on the sticky header once the page scrolls.
    var header = document.querySelector('[data-site-header]');
    if (header) {
        var onScroll = function () { header.classList.toggle('is-scrolled', window.scrollY > 8); };
        window.addEventListener('scroll', onScroll, { passive: true });
        onScroll();
    }

    // "Copy link" share button on article pages.
    document.addEventListener('click', function (event) {
        var button = event.target.closest('[data-copy-link]');
        if (!button || !navigator.clipboard) return;

        navigator.clipboard.writeText(button.getAttribute('data-copy-link')).then(function () {
            var icon = button.querySelector('i');
            button.classList.add('copied');
            if (icon) icon.className = 'bi bi-check2';
            button.setAttribute('aria-label', 'Link copied');
            setTimeout(function () {
                button.classList.remove('copied');
                if (icon) icon.className = 'bi bi-link-45deg';
                button.setAttribute('aria-label', 'Copy link');
            }, 2000);
        });
    });
})();
