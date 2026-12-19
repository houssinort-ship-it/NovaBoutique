/**
 * Petits comportements d'interface partagés (menu, panier, formulaires, messages).
 * Aucune dépendance hors jQuery, déjà chargé par le layout.
 */
(function () {
  'use strict';

  /* --------------------------------------------------- En-tête au défilement */
  const header = document.querySelector('[data-header]');
  if (header) {
    const ombre = function () {
      header.classList.toggle('is-scrolled', window.scrollY > 8);
    };
    ombre();
    window.addEventListener('scroll', ombre, { passive: true });
  }

  /* ---------------------------------------------------------------- Menu mobile */
  const mobileMenu = document.querySelector('[data-menu]');
  const mobileMenuToggle = document.querySelector('[data-menu-toggle]');

  if (mobileMenu && mobileMenuToggle) {
    const setMenu = function (open) {
      mobileMenu.classList.toggle('is-open', open);
      mobileMenuToggle.setAttribute('aria-expanded', String(open));
      mobileMenuToggle.setAttribute('aria-label', open ? 'Fermer le menu' : 'Ouvrir le menu');
    };

    mobileMenuToggle.addEventListener('click', function () {
      setMenu(!mobileMenu.classList.contains('is-open'));
    });

    document.addEventListener('keydown', function (event) {
      if (event.key === 'Escape' && mobileMenu.classList.contains('is-open')) {
        setMenu(false);
        mobileMenuToggle.focus();
      }
    });
  }

  document.querySelectorAll('[data-dropdown]').forEach(function (dropdown) {
    const toggle = dropdown.querySelector('[data-dropdown-toggle]');
    const menu = dropdown.querySelector('[data-dropdown-menu]');
    if (!toggle || !menu) return;

    toggle.addEventListener('click', function () {
      const isOpen = !menu.hasAttribute('hidden');
      menu.toggleAttribute('hidden', isOpen);
      toggle.setAttribute('aria-expanded', String(!isOpen));
    });

    document.addEventListener('click', function (event) {
      if (!dropdown.contains(event.target)) {
        menu.setAttribute('hidden', '');
        toggle.setAttribute('aria-expanded', 'false');
      }
    });

    dropdown.addEventListener('keydown', function (event) {
      if (event.key === 'Escape') {
        menu.setAttribute('hidden', '');
        toggle.setAttribute('aria-expanded', 'false');
        toggle.focus();
      }
    });
  });

  /* ------------------------------------------------- Menu latéral des catégories */
  const sidebar = document.getElementById('sidebar');
  const mainContent = document.getElementById('mainContent');
  const toggleButton = document.getElementById('toggleMenu');

  if (sidebar && toggleButton && mainContent) {
    const workspace = document.querySelector('[data-workspace]');

    const setState = function (open) {
      sidebar.hidden = !open;
      sidebar.style.display = open ? 'block' : 'none';
      if (workspace) workspace.classList.toggle('is-sidebar-open', open);
      mainContent.classList.toggle('col-md-10', open);
      mainContent.classList.toggle('col-md-12', !open);
      toggleButton.setAttribute('aria-expanded', String(open));
      document.cookie = 'nova.sidebar=' + (open ? '1' : '0') + ';path=/;max-age=31536000;samesite=lax';
    };

    toggleButton.addEventListener('click', function () {
      setState(sidebar.hidden);
    });

    // Le menu reste ouvert d'une page à l'autre si l'utilisateur l'a choisi.
    if (document.cookie.indexOf('nova.sidebar=1') !== -1) {
      setState(true);
    }
  }

  /* ------------------------------------------- Entrée de page et apparitions */
  window.requestAnimationFrame(function () {
    document.documentElement.classList.add('is-loaded');
  });

  const prefersReduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  // Apparition des sections au défilement (une seule fois, sans effet si désactivé)
  const sections = document.querySelectorAll('.reveal');
  if (sections.length && 'IntersectionObserver' in window && !prefersReduced) {
    const observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          observer.unobserve(entry.target);
        }
      });
    }, { rootMargin: '0px 0px -12% 0px', threshold: 0.12 });

    sections.forEach(function (section) { observer.observe(section); });
  } else {
    sections.forEach(function (section) { section.classList.add('is-visible'); });
  }

  // Compteurs : les chiffres montent une seule fois
  const compteurs = document.querySelectorAll('[data-count]');
  compteurs.forEach(function (element) {
    const cible = parseInt(element.getAttribute('data-count'), 10);
    if (Number.isNaN(cible) || prefersReduced || cible === 0) return;

    const duree = 900;
    const debut = performance.now();
    element.textContent = '0';

    const animer = function (maintenant) {
      const avancement = Math.min((maintenant - debut) / duree, 1);
      const valeur = Math.round(cible * (1 - Math.pow(1 - avancement, 3)));
      element.textContent = String(valeur);
      if (avancement < 1) window.requestAnimationFrame(animer);
    };

    window.requestAnimationFrame(animer);
  });

  /* ------------------------------------------------------------- Messages flash */
  document.querySelectorAll('[data-flash-close]').forEach(function (button) {
    button.addEventListener('click', function () {
      const flash = button.closest('[data-flash]');
      if (flash) flash.remove();
    });
  });

  document.querySelectorAll('[data-flash]').forEach(function (flash) {
    window.setTimeout(function () {
      flash.style.transition = 'opacity 220ms ease';
      flash.style.opacity = '0';
      window.setTimeout(function () { flash.remove(); }, 240);
    }, 6000);
  });

  /* --------------------------------------------------- Tri automatique (liste) */
  document.querySelectorAll('[data-auto-submit]').forEach(function (select) {
    select.addEventListener('change', function () {
      const form = select.form;
      if (form) form.submit();
    });
  });

  /* ---------------------------------------- Aperçu de l'image et image de repli */
  document.querySelectorAll('[data-image-fallback]').forEach(function (image) {
    image.addEventListener('error', function () {
      image.classList.add('is-hidden');
      const fallback = image.nextElementSibling;
      if (fallback && fallback.classList.contains('image-placeholder')) {
        fallback.classList.remove('is-hidden');
      }
    }, { once: true });
  });

  document.querySelectorAll('[data-image-preview]').forEach(function (input) {
    input.addEventListener('change', function () {
      const file = input.files && input.files[0];
      if (!file || !file.type.startsWith('image/')) return;

      const preview = document.getElementById(input.dataset.imagePreview);
      if (!preview) return;

      const image = document.createElement('img');
      image.src = URL.createObjectURL(file);
      image.alt = 'Aperçu de ' + file.name;
      image.onload = function () { URL.revokeObjectURL(image.src); };

      const label = document.createElement('span');
      label.className = 'upload-control__text';
      label.textContent = file.name;
      preview.replaceChildren(image, label);
    });
  });
})();
