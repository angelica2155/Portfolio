// Angelica's Garden: small, dependency-free behaviours for the whole site.
(function () {
    'use strict';

    function $(sel, root) { return (root || document).querySelector(sel); }
    function $$(sel, root) { return Array.prototype.slice.call((root || document).querySelectorAll(sel)); }

    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function toast(message) {
        var t = document.createElement('div');
        t.className = 'toast';
        t.setAttribute('role', 'status');
        t.textContent = message;
        document.body.appendChild(t);
        setTimeout(function () { t.remove(); }, 2400);
    }

    // ---------------------------------------------------------------
    // 1. Menu button on narrow screens
    // ---------------------------------------------------------------
    var navToggle = $('[data-nav-toggle]');
    var nav = $('#site-nav');
    if (navToggle && nav) {
        var setMenu = function (open) {
            nav.classList.toggle('is-open', open);
            navToggle.setAttribute('aria-expanded', open ? 'true' : 'false');
            navToggle.setAttribute('aria-label', open ? 'Close menu' : 'Open menu');
        };
        navToggle.addEventListener('click', function () { setMenu(!nav.classList.contains('is-open')); });
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && nav.classList.contains('is-open')) { setMenu(false); navToggle.focus(); }
        });
        document.addEventListener('click', function (e) {
            if (nav.classList.contains('is-open') && !nav.contains(e.target) && !navToggle.contains(e.target)) setMenu(false);
        });
    }

    // ---------------------------------------------------------------
    // 2. "Are you sure?" before a form is sent  (<form data-confirm="...">)
    // ---------------------------------------------------------------
    var confirmDialog = $('#confirm-dialog');
    if (confirmDialog && typeof confirmDialog.showModal === 'function') {
        var pendingForm = null;

        document.addEventListener('submit', function (e) {
            var form = e.target;
            if (!(form instanceof HTMLFormElement) || !form.hasAttribute('data-confirm')) return;
            if (form.__confirmed) return;

            e.preventDefault();
            pendingForm = form;
            $('#confirm-title').textContent = form.getAttribute('data-confirm-title') || 'Are you sure?';
            $('#confirm-text').textContent = form.getAttribute('data-confirm');
            $('#confirm-ok').textContent = form.getAttribute('data-confirm-ok') || 'Yes, remove';
            confirmDialog.showModal();
        });

        confirmDialog.addEventListener('close', function () {
            var form = pendingForm;
            var answer = confirmDialog.returnValue;
            pendingForm = null;
            confirmDialog.returnValue = '';
            if (form && answer === 'ok') {
                form.__confirmed = true;
                if (form.requestSubmit) form.requestSubmit(); else form.submit();
            }
        });
    }

    // ---------------------------------------------------------------
    // 3. Photo viewer  (<a|button data-lightbox="group" data-full="..." data-caption="...">)
    // ---------------------------------------------------------------
    var lightbox = $('#lightbox');
    if (lightbox && typeof lightbox.showModal === 'function') {
        var lbImage = $('#lb-image');
        var lbCaption = $('#lb-caption');
        var lbItems = [];
        var lbIndex = 0;

        var showPhoto = function (i) {
            lbIndex = (i + lbItems.length) % lbItems.length;
            var item = lbItems[lbIndex];
            lbImage.src = item.getAttribute('data-full') || item.getAttribute('href') || '';
            lbImage.alt = item.getAttribute('data-alt') || '';
            lbCaption.textContent = item.getAttribute('data-caption') || '';
        };

        document.addEventListener('click', function (e) {
            var trigger = e.target.closest ? e.target.closest('[data-lightbox]') : null;
            if (!trigger) return;
            e.preventDefault();
            var group = trigger.getAttribute('data-lightbox');
            lbItems = $$('[data-lightbox]').filter(function (el) { return el.getAttribute('data-lightbox') === group; });
            lightbox.toggleAttribute('data-single', lbItems.length < 2);
            showPhoto(lbItems.indexOf(trigger));
            lightbox.showModal();
        });

        $('[data-lb-close]').addEventListener('click', function () { lightbox.close(); });
        $('[data-lb-prev]').addEventListener('click', function () { showPhoto(lbIndex - 1); });
        $('[data-lb-next]').addEventListener('click', function () { showPhoto(lbIndex + 1); });
        lightbox.addEventListener('click', function (e) { if (e.target === lightbox) lightbox.close(); });
        lightbox.addEventListener('keydown', function (e) {
            if (lbItems.length < 2) return;
            if (e.key === 'ArrowLeft') showPhoto(lbIndex - 1);
            if (e.key === 'ArrowRight') showPhoto(lbIndex + 1);
        });
        lightbox.addEventListener('close', function () { lbImage.removeAttribute('src'); });
    }

    // ---------------------------------------------------------------
    // 4. Home page: the strip of project cards with its diamond pager
    // ---------------------------------------------------------------
    var deck = $('[data-deck]');
    if (deck) {
        var tiles = $$('[data-tile]', deck);
        var dots = $$('[data-deck-dot]');
        var now = $('[data-deck-now]');
        var current = 0;
        var paused = false;

        var pad = function (n) { return n < 10 ? '0' + n : String(n); };
        var go = function (n) {
            if (!tiles.length) return;
            current = (n + tiles.length) % tiles.length;
            tiles.forEach(function (t, i) { t.classList.toggle('is-active', i === current); });
            dots.forEach(function (d, i) {
                d.classList.toggle('is-active', i === current);
                d.setAttribute('aria-current', i === current ? 'true' : 'false');
            });
            if (now) now.textContent = pad(current + 1);
        };

        tiles.forEach(function (t, i) {
            t.addEventListener('mouseenter', function () { go(i); });
            t.addEventListener('focus', function () { go(i); });
        });
        dots.forEach(function (d, i) { d.addEventListener('click', function () { go(i); }); });

        var prev = $('[data-deck-prev]');
        var next = $('[data-deck-next]');
        if (prev) prev.addEventListener('click', function () { go(current - 1); });
        if (next) next.addEventListener('click', function () { go(current + 1); });

        var narrow = window.matchMedia && window.matchMedia('(max-width: 720px)').matches;
        if (!reduceMotion && !narrow && tiles.length > 1) {
            setInterval(function () { if (!paused) go(current + 1); }, 6500);
            deck.addEventListener('mouseenter', function () { paused = true; });
            deck.addEventListener('mouseleave', function () { paused = false; });
            deck.addEventListener('focusin', function () { paused = true; });
            deck.addEventListener('focusout', function () { paused = false; });
        }
        go(0);
    }

    // ---------------------------------------------------------------
    // 5. Show / hide password
    // ---------------------------------------------------------------
    $$('[data-toggle-password]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            var input = document.getElementById(btn.getAttribute('data-toggle-password'));
            if (!input) return;
            var reveal = input.type === 'password';
            input.type = reveal ? 'text' : 'password';
            btn.setAttribute('aria-pressed', reveal ? 'true' : 'false');
            btn.setAttribute('aria-label', reveal ? 'Hide password' : 'Show password');
        });
    });

    // ---------------------------------------------------------------
    // 6. Copy a link  (<button data-copy="/u/name">)
    // ---------------------------------------------------------------
    function copyText(text, done) {
        var fallback = function () {
            var area = document.createElement('textarea');
            area.value = text;
            area.setAttribute('readonly', '');
            area.style.position = 'fixed';
            area.style.opacity = '0';
            document.body.appendChild(area);
            area.select();
            try { document.execCommand('copy'); done(); } catch (err) { /* nothing more to try */ }
            area.remove();
        };
        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text).then(done, fallback);
        } else {
            fallback();
        }
    }

    $$('[data-copy]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            var text = btn.getAttribute('data-copy') || '';
            if (text.charAt(0) === '/') text = window.location.origin + text;
            copyText(text, function () { toast('Link copied. Share it with anyone!'); });
        });
    });

    // ---------------------------------------------------------------
    // 7. Filter chips on a public portfolio
    //    <div data-filter-group="#grid"><button data-filter="all|CODE">
    //    <article data-course="CODE">
    // ---------------------------------------------------------------
    $$('[data-filter-group]').forEach(function (group) {
        var target = $(group.getAttribute('data-filter-group'));
        if (!target) return;
        var cards = $$('[data-course]', target);
        var none = $('[data-filter-empty]', target.parentNode);
        var buttons = $$('[data-filter]', group);

        buttons.forEach(function (btn) {
            btn.addEventListener('click', function () {
                var value = btn.getAttribute('data-filter');
                var shown = 0;
                buttons.forEach(function (b) {
                    var on = b === btn;
                    b.classList.toggle('is-active', on);
                    b.setAttribute('aria-pressed', on ? 'true' : 'false');
                });
                cards.forEach(function (card) {
                    var match = value === 'all' || card.getAttribute('data-course') === value;
                    card.hidden = !match;
                    if (match) shown++;
                });
                if (none) none.hidden = shown !== 0;
            });
        });
    });

    // ---------------------------------------------------------------
    // 8. Character counter under a text area  (<span data-counter="Id" data-max="500">)
    // ---------------------------------------------------------------
    $$('[data-counter]').forEach(function (out) {
        var input = document.getElementById(out.getAttribute('data-counter'));
        if (!input) return;
        var max = out.getAttribute('data-max');
        var update = function () { out.textContent = input.value.length + ' / ' + max; };
        input.addEventListener('input', update);
        update();
    });

    // ---------------------------------------------------------------
    // 9. Live avatar preview on "Edit profile"
    // ---------------------------------------------------------------
    var avatarSource = $('[data-avatar-source]');
    var avatarPreview = $('[data-avatar-preview]');
    if (avatarSource && avatarPreview) {
        var letter = avatarPreview.getAttribute('data-letter') || '?';
        var paint = function () {
            var value = avatarSource.value.trim();
            if (/^https?:\/\//i.test(value)) {
                var img = document.createElement('img');
                img.alt = '';
                img.onerror = function () { avatarPreview.textContent = letter; };
                img.src = value;
                avatarPreview.textContent = '';
                avatarPreview.appendChild(img);
            } else {
                avatarPreview.textContent = letter;
            }
        };
        avatarSource.addEventListener('change', paint);
        avatarSource.addEventListener('blur', paint);
    }

    // ---------------------------------------------------------------
    // 10. First click on a submit button always counts
    //     When a field shows an error, then gets fixed, pressing the button moves the focus away from
    //     the field. The error line disappears, the button jumps up and the click is lost. Keeping the
    //     focus where it is while the button is pressed avoids that. (The click itself still happens.)
    // ---------------------------------------------------------------
    document.addEventListener('mousedown', function (e) {
        var target = e.target;
        var button = target && target.closest ? target.closest('form button[type="submit"], form input[type="submit"]') : null;
        if (button && !button.disabled && e.button === 0) e.preventDefault();
    });
})();
