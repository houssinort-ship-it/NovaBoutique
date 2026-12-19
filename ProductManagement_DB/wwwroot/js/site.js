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

  /* ------------------------------------------- Tiroir des filtres (catalogue mobile) */
  document.querySelectorAll('[data-filters-toggle]').forEach(function (button) {
    const target = document.getElementById(button.getAttribute('aria-controls'));
    if (!target) return;

    button.addEventListener('click', function () {
      const open = target.classList.toggle('is-open');
      button.setAttribute('aria-expanded', String(open));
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

  /* -------------------------------------- Suggestions du champ de recherche */
  document.querySelectorAll('[data-suggest-url]').forEach(function (input) {
    const endpoint = input.dataset.suggestUrl;
    if (!endpoint) return;

    const host = input.parentElement;
    if (host && window.getComputedStyle(host).position === 'static') {
      host.style.position = 'relative';
    }

    const list = document.createElement('ul');
    list.className = 'suggest';
    list.id = input.id + 'Suggestions';
    list.hidden = true;
    list.setAttribute('role', 'listbox');
    host.appendChild(list);

    input.setAttribute('role', 'combobox');
    input.setAttribute('aria-autocomplete', 'list');
    input.setAttribute('aria-expanded', 'false');
    input.setAttribute('aria-controls', list.id);
    input.setAttribute('autocomplete', 'off');

    let items = [];
    let active = -1;
    let timer = null;
    let request = null;

    function close() {
      list.hidden = true;
      list.replaceChildren();
      items = [];
      active = -1;
      input.setAttribute('aria-expanded', 'false');
      input.removeAttribute('aria-activedescendant');
    }

    function highlight(index) {
      const options = list.querySelectorAll('.suggest__item');
      if (!options.length) return;
      active = (index + options.length) % options.length;
      options.forEach(function (option, position) {
        option.classList.toggle('is-active', position === active);
        option.setAttribute('aria-selected', position === active ? 'true' : 'false');
      });
      input.setAttribute('aria-activedescendant', options[active].id);
    }

    function paint(data) {
      items = Array.isArray(data) ? data : [];
      list.replaceChildren();

      if (!items.length) {
        close();
        return;
      }

      items.forEach(function (item, index) {
        const option = document.createElement('li');
        option.className = 'suggest__item';
        option.id = list.id + '-' + index;
        option.setAttribute('role', 'option');
        option.setAttribute('aria-selected', 'false');

        // Le serveur sérialise en PascalCase (voir AddJsonOptions) ; on tolère les deux écritures.
        const name = document.createElement('b');
        name.textContent = item.Name || item.name || '';
        const meta = document.createElement('span');
        meta.textContent = (item.CategoryName || item.categoryName || '') + ' · ' + (item.PriceText || item.priceText || '');

        option.append(name, meta);
        option.addEventListener('mousedown', function (event) {
          event.preventDefault();
          window.location.href = item.Url || item.url;
        });

        list.appendChild(option);
      });

      list.hidden = false;
      input.setAttribute('aria-expanded', 'true');
      highlight(0);
    }

    function search(value) {
      if (request) request.abort();
      request = new AbortController();

      fetch(endpoint + '?q=' + encodeURIComponent(value), {
        signal: request.signal,
        headers: { Accept: 'application/json' }
      })
        .then(function (response) { return response.ok ? response.json() : []; })
        .then(paint)
        .catch(function (error) {
          if (error.name !== 'AbortError') close();
        });
    }

    input.addEventListener('input', function () {
      const value = input.value.trim();
      window.clearTimeout(timer);

      if (value.length < 2) {
        if (request) request.abort();
        close();
        return;
      }

      timer = window.setTimeout(function () { search(value); }, 160);
    });

    input.addEventListener('keydown', function (event) {
      if (list.hidden || !items.length) return;

      if (event.key === 'ArrowDown') {
        event.preventDefault();
        highlight(active + 1);
      } else if (event.key === 'ArrowUp') {
        event.preventDefault();
        highlight(active - 1);
      } else if (event.key === 'Enter' && active > -1) {
        event.preventDefault();
        window.location.href = items[active].Url || items[active].url;
      } else if (event.key === 'Escape') {
        close();
      }
    });

    input.addEventListener('blur', function () {
      window.setTimeout(close, 120);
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

  /* ================================================================ Panier */
  (function () {
    const drawer = document.querySelector('[data-mini-cart]');
    const body = document.querySelector('[data-mini-cart-body]');
    const scrim = document.querySelector('.mini-cart-scrim');

    function money(value) {
      const n = Number(value || 0);
      try {
        return n.toLocaleString('fr-TN', { minimumFractionDigits: 3, maximumFractionDigits: 3 });
      } catch (error) {
        return n.toFixed(3);
      }
    }

    function toast(message, isError) {
      if (!message) return;
      let zone = document.querySelector('.nova-toast-zone');
      if (!zone) {
        zone = document.createElement('div');
        zone.className = 'nova-toast-zone';
        zone.setAttribute('role', 'status');
        zone.setAttribute('aria-live', 'polite');
        document.body.appendChild(zone);
      }

      const item = document.createElement('div');
      item.className = 'nova-toast' + (isError ? ' nova-toast--error' : ' nova-toast--success');
      const icon = document.createElement('span');
      icon.className = 'nova-toast__icon';
      icon.setAttribute('aria-hidden', 'true');
      icon.textContent = isError ? '!' : '✓';
      const text = document.createElement('p');
      text.textContent = message;
      item.append(icon, text);
      zone.appendChild(item);

      window.setTimeout(function () {
        item.style.transition = 'opacity 200ms ease, transform 200ms ease';
        item.style.opacity = '0';
        item.style.transform = 'translateY(6px)';
        window.setTimeout(function () { item.remove(); }, 220);
      }, 4200);
    }

    window.novaToast = toast;

    function loadDrawer() {
      if (!body) return;
      fetch('/Panier/MiniCart', { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
        .then(function (response) { return response.ok ? response.text() : ''; })
        .then(function (html) { if (html) body.innerHTML = html; })
        .catch(function () { /* silencieux */ });
    }

    function openDrawer() {
      if (!drawer) return;
      drawer.hidden = false;
      if (scrim) scrim.hidden = false;
      document.documentElement.classList.add('is-mini-cart-open');
      loadDrawer();
      const closeButton = drawer.querySelector('[data-mini-cart-close]');
      if (closeButton) closeButton.focus();
    }

    function closeDrawer() {
      if (!drawer) return;
      drawer.hidden = true;
      if (scrim) scrim.hidden = true;
      document.documentElement.classList.remove('is-mini-cart-open');
    }

    function paintBadges(count) {
      document.querySelectorAll('[data-cart-count]').forEach(function (badge) {
        if (count > 0) {
          badge.textContent = String(count);
          badge.hidden = false;
        } else {
          badge.hidden = true;
        }
      });
    }

    function refresh() {
      return fetch('/Panier/Resume', { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
        .then(function (response) { return response.ok ? response.json() : null; })
        .then(function (data) {
          if (!data) return;

          paintBadges(data.count || 0);

          const subtotal = document.getElementById('cart-subtotal');
          if (subtotal) subtotal.textContent = money(data.subtotal);

          const shipping = document.getElementById('cart-shipping');
          if (shipping) shipping.textContent = data.freeShipping ? 'Offerte' : money(data.shipping) + ' TND';

          const discount = document.getElementById('cart-discount');
          if (discount) discount.textContent = money(data.discount);

          const total = document.getElementById('totalapayer');
          if (total) total.textContent = money(data.total);

          if (drawer && !drawer.hidden) loadDrawer();
        })
        .catch(function () { /* silencieux */ });
    }

    window.novaCart = { refresh: refresh, open: openDrawer, close: closeDrawer };

    document.querySelectorAll('[data-mini-cart-open]').forEach(function (link) {
      link.addEventListener('click', function (event) {
        event.preventDefault();
        openDrawer();
      });
    });

    document.querySelectorAll('[data-mini-cart-close]').forEach(function (button) {
      button.addEventListener('click', closeDrawer);
    });

    document.addEventListener('keydown', function (event) {
      if (event.key === 'Escape' && drawer && !drawer.hidden) closeDrawer();
    });

    /* Ajout au panier depuis la fiche article, sans rechargement. */
    document.querySelectorAll('[data-add-form]').forEach(function (form) {
      form.addEventListener('submit', function (event) {
        if (!window.fetch || !window.FormData) return;

        event.preventDefault();
        const payload = new FormData(form);

        fetch('/Panier/AjouterAjax', {
          method: 'POST',
          body: payload,
          headers: { 'X-Requested-With': 'XMLHttpRequest' },
          credentials: 'same-origin'
        })
          .then(function (response) {
            if (!response.ok) throw new Error('http');
            return response.json();
          })
          .then(function (result) {
            refresh();
            if (result && result.ok) {
              openDrawer();
            } else if (result && result.message) {
              toast(result.message, true);
            }
          })
          .catch(function () { form.submit(); });
      });
    });
  })();

  /* ============================================================== Favoris */
  (function () {
    const buttons = document.querySelectorAll('[data-wishlist-toggle]');
    if (!buttons.length) return;

    function csrf() {
      const input = document.querySelector('[data-csrf] input[name="__RequestVerificationToken"]');
      return input ? input.value : '';
    }

    buttons.forEach(function (button) {
      button.addEventListener('click', function () {
        const id = button.getAttribute('data-product-id');
        if (!id) return;

        const body = new URLSearchParams();
        body.set('productId', id);
        body.set('__RequestVerificationToken', csrf());

        fetch('/Wishlist/Toggle', {
          method: 'POST',
          headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'X-Requested-With': 'XMLHttpRequest' },
          body: body.toString(),
          credentials: 'same-origin'
        })
          .then(function (response) { return response.ok ? response.json() : Promise.reject(response.status); })
          .then(function (data) {
            if (data && data.error === 'auth') {
              window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(window.location.pathname);
              return;
            }

            const active = !!data.added;
            button.classList.toggle('is-active', active);
            button.setAttribute('aria-pressed', String(active));

            if (typeof window.novaToast === 'function') {
              window.novaToast(data.message || (active ? 'Ajouté à vos favoris.' : 'Retiré de vos favoris.'), false);
            }

            if (button.getAttribute('data-remove-card') === 'true' && !active) {
              const card = button.closest('[data-wishlist-card]');
              if (card) {
                card.style.transition = 'opacity 180ms ease, transform 180ms ease';
                card.style.opacity = '0';
                card.style.transform = 'scale(.98)';
                window.setTimeout(function () { card.remove(); }, 190);
              }
            }
          })
          .catch(function () {
            if (typeof window.novaToast === 'function') {
              window.novaToast('Action impossible pour le moment.', true);
            }
          });
      });
    });
  })();

  /* ================================================= Outils de site (UX) */
  (function () {
    var themeBtn = document.querySelector('[data-theme-toggle]');
    function applyTheme(dark) {
      if (dark) { document.documentElement.setAttribute('data-theme', 'dark'); }
      else { document.documentElement.removeAttribute('data-theme'); }
      if (themeBtn) {
        themeBtn.setAttribute('aria-pressed', String(dark));
        themeBtn.setAttribute('aria-label', dark ? 'Activer le thème clair' : 'Activer le thème sombre');
      }
      try { localStorage.setItem('nova.theme', dark ? 'dark' : 'light'); } catch (e) { }
    }
    if (themeBtn) {
      themeBtn.addEventListener('click', function () {
        applyTheme(document.documentElement.getAttribute('data-theme') !== 'dark');
      });
    }

    var topBtn = document.querySelector('[data-back-to-top]');
    if (topBtn) {
      var toggleTop = function () { topBtn.hidden = window.scrollY < 500; };
      toggleTop();
      window.addEventListener('scroll', toggleTop, { passive: true });
      topBtn.addEventListener('click', function () { window.scrollTo({ top: 0, behavior: 'smooth' }); });
    }

    var banner = document.querySelector('[data-cookie-banner]');
    if (banner) {
      var choice = null;
      try { choice = localStorage.getItem('nova.cookie'); } catch (e) { }
      if (!choice) { window.setTimeout(function () { banner.hidden = false; }, 800); }
      var decide = function (value) {
        try { localStorage.setItem('nova.cookie', value); } catch (e) { }
        banner.hidden = true;
      };
      var accept = banner.querySelector('[data-cookie-accept]');
      var refuse = banner.querySelector('[data-cookie-refuse]');
      if (accept) accept.addEventListener('click', function () { decide('accepted'); });
      if (refuse) refuse.addEventListener('click', function () { decide('refused'); });
    }

    function confirmModal(message, onConfirm) {
      var overlay = document.createElement('div');
      overlay.className = 'confirm-overlay';
      var box = document.createElement('div');
      box.className = 'confirm-modal';
      box.setAttribute('role', 'dialog');
      box.setAttribute('aria-modal', 'true');
      var text = document.createElement('p');
      text.textContent = message;
      var actions = document.createElement('div');
      actions.className = 'confirm-modal__actions';
      var cancel = document.createElement('button');
      cancel.type = 'button'; cancel.className = 'button button--secondary'; cancel.textContent = 'Annuler';
      var ok = document.createElement('button');
      ok.type = 'button'; ok.className = 'button button--primary'; ok.textContent = 'Confirmer';
      actions.append(cancel, ok);
      box.append(text, actions);
      overlay.appendChild(box);
      document.body.appendChild(overlay);
      var close = function () { overlay.remove(); };
      cancel.addEventListener('click', close);
      overlay.addEventListener('click', function (e) { if (e.target === overlay) close(); });
      document.addEventListener('keydown', function esc(e) { if (e.key === 'Escape') { close(); document.removeEventListener('keydown', esc); } });
      ok.addEventListener('click', function () { close(); onConfirm(); });
    }

    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
      form.addEventListener('submit', function (event) {
        if (form.dataset.confirmed === 'true') return;
        event.preventDefault();
        confirmModal(form.getAttribute('data-confirm') || 'Confirmer cette action ?', function () {
          form.dataset.confirmed = 'true';
          form.submit();
        });
      });
    });
  })();
})();