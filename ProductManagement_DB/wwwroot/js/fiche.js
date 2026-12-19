/**
 * Fiche article : galerie (vignettes, zoom au survol, loupe plein écran),
 * sélecteur de quantité borné au stock et partage.
 * Aucune requête réseau : tout est local, le panier passe par le formulaire serveur.
 */
(function () {
  'use strict';

  var gallery = document.querySelector('[data-gallery]');
  var stage = document.querySelector('[data-zoom-stage]');
  var main = document.querySelector('[data-zoom-image]');
  var toggle = document.querySelector('[data-zoom-toggle]');
  var lightbox = document.querySelector('[data-lightbox]');
  var lightboxImage = document.querySelector('[data-lightbox-image]');
  var closeButton = document.querySelector('[data-lightbox-close]');
  var reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  /* ------------------------------------------------------------------ Galerie */
  function showImage(button) {
    if (!main || !button) return;

    var source = button.getAttribute('data-src');
    if (!source) return;

    main.src = source;
    main.alt = button.getAttribute('data-alt') || main.alt;
    if (lightboxImage) {
      lightboxImage.src = source;
      lightboxImage.alt = main.alt;
    }

    gallery.querySelectorAll('[data-gallery-thumb]').forEach(function (item) {
      var active = item === button;
      item.classList.toggle('is-active', active);
      item.setAttribute('aria-pressed', active ? 'true' : 'false');
    });
  }

  if (gallery) {
    gallery.addEventListener('click', function (event) {
      var thumb = event.target.closest('[data-gallery-thumb]');
      if (thumb) {
        showImage(thumb);
      }
    });
  }

  /* --------------------------------------------------------------------- Zoom */
  function setZoomOrigin(event) {
    if (!stage || !main) return;

    var bounds = stage.getBoundingClientRect();
    var x = ((event.clientX - bounds.left) / bounds.width) * 100;
    var y = ((event.clientY - bounds.top) / bounds.height) * 100;

    main.style.transformOrigin = Math.min(100, Math.max(0, x)) + '% ' + Math.min(100, Math.max(0, y)) + '%';
  }

  if (stage && main && window.matchMedia('(hover: hover) and (pointer: fine)').matches && !reducedMotion) {
    stage.addEventListener('pointermove', setZoomOrigin);
    stage.addEventListener('pointerenter', function (event) {
      setZoomOrigin(event);
      stage.classList.add('is-zoomed');
    });
    stage.addEventListener('pointerleave', function () {
      stage.classList.remove('is-zoomed');
    });
  }

  /* ------------------------------------------------------------- Plein écran */
  function openLightbox() {
    if (!lightbox || !main) return;

    if (typeof lightbox.showModal === 'function') {
      lightboxImage.src = main.src;
      lightboxImage.alt = main.alt;
      lightbox.showModal();
      if (toggle) toggle.setAttribute('aria-pressed', 'true');
    } else {
      window.open(main.src, '_blank', 'noopener');
    }
  }

  function closeLightbox() {
    if (!lightbox) return;
    lightbox.close();
    if (toggle) toggle.setAttribute('aria-pressed', 'false');
  }

  if (toggle) {
    toggle.addEventListener('click', openLightbox);
  }

  if (main) {
    main.addEventListener('click', openLightbox);
    main.style.cursor = 'zoom-in';
  }

  if (lightbox) {
    lightbox.addEventListener('click', function (event) {
      if (event.target === lightbox) closeLightbox();
    });
  }

  if (closeButton) {
    closeButton.addEventListener('click', closeLightbox);
  }

  /* ----------------------------------------------------------------- Quantité */
  var input = document.querySelector('[data-qty-input]');
  var down = document.querySelector('[data-qty-down]');
  var up = document.querySelector('[data-qty-up]');

  function clamp(value) {
    if (!input) return 1;

    var max = parseInt(input.getAttribute('max'), 10) || 1;
    var number = parseInt(value, 10);
    if (isNaN(number)) number = 1;

    return Math.min(max, Math.max(1, number));
  }

  function step(delta) {
    if (!input) return;
    input.value = clamp((parseInt(input.value, 10) || 1) + delta);
    input.dispatchEvent(new Event('change', { bubbles: true }));
  }

  if (down) down.addEventListener('click', function () { step(-1); });
  if (up) up.addEventListener('click', function () { step(1); });
  if (input) {
    input.addEventListener('change', function () {
      input.value = clamp(input.value);
    });
    input.addEventListener('blur', function () {
      input.value = clamp(input.value);
    });
  }

  /* ------------------------------------------------------------------ Partage */
  var feedback = document.querySelector('[data-share-feedback]');
  var feedbackTimer = null;

  function signaler(message) {
    if (!feedback) return;
    feedback.textContent = message;
    window.clearTimeout(feedbackTimer);
    feedbackTimer = window.setTimeout(function () {
      feedback.textContent = '';
    }, 4000);
  }

  document.querySelectorAll('[data-share]').forEach(function (button) {
    button.addEventListener('click', function () {
      var mode = button.getAttribute('data-share');
      var url = window.location.href.split('#')[0];
      var label = document.querySelector('.fiche__title');
      var title = label ? label.textContent.trim() : document.title;

      if (mode === 'native') {
        if (navigator.share) {
          navigator.share({ title: title, url: url }).catch(function () { /* annulation */ });
          return;
        }

        if (navigator.clipboard && navigator.clipboard.writeText) {
          navigator.clipboard.writeText(url).then(function () {
            signaler('Lien copié dans le presse-papiers.');
          }).catch(function () {
            signaler('Copie impossible : sélectionnez l’adresse du navigateur.');
          });
          return;
        }

        signaler('Copiez l’adresse depuis la barre du navigateur.');
        return;
      }

      if (mode === 'copy') {
        if (navigator.clipboard && navigator.clipboard.writeText) {
          navigator.clipboard.writeText(url).then(function () {
            signaler('Lien copié dans le presse-papiers.');
          }).catch(function () {
            signaler('Copie impossible : sélectionnez l’adresse du navigateur.');
          });
        } else {
          signaler('Copie non prise en charge par ce navigateur.');
        }
      }
    });
  });
})();
