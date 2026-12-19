/**
 * Panier en AJAX : une unité de plus, une unité de moins, retrait d'une ligne.
 * Les totaux sont recalculés côté serveur ; l'affichage est mis à jour sans rechargement.
 */
(function () {
  'use strict';

  var culture = 'fr-TN';

  function montant(valeur) {
    var nombre = Number(valeur || 0);
    try {
      return nombre.toLocaleString(culture, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    } catch (error) {
      return nombre.toFixed(2);
    }
  }

  function signaler(element, texte) {
    if (!element) return;
    element.textContent = texte;
    element.classList.remove('is-updated');
    // Force la réexécution de l'animation.
    void element.offsetWidth;
    element.classList.add('is-updated');
  }

  function mettreAJourBadge(quantite) {
    document.querySelectorAll('[data-cart-count]').forEach(function (badge) {
      const valeur = Number(quantite || 0);
      if (valeur > 0) {
        signaler(badge, String(valeur));
        badge.hidden = false;
      } else {
        badge.hidden = true;
      }
    });
  }

  function bandeau(message, estErreur) {
    var zone = document.querySelector('.nova-flash');
    if (!zone) {
      zone = document.createElement('div');
      zone.className = 'nova-flash';
      zone.setAttribute('role', 'status');
      var main = document.getElementById('main-content');
      (main || document.body).prepend(zone);
    }

    var item = document.createElement('div');
    item.className = 'nova-flash__item' + (estErreur ? ' nova-flash__item--error' : ' nova-flash__item--success');
    var icone = document.createElement('span');
    icone.className = 'nova-flash__icon';
    icone.setAttribute('aria-hidden', 'true');
    icone.textContent = estErreur ? '!' : '✓';
    var texte = document.createElement('p');
    texte.textContent = message;
    item.appendChild(icone);
    item.appendChild(texte);
    zone.prepend(item);

    window.setTimeout(function () {
      item.style.transition = 'opacity 200ms ease';
      item.style.opacity = '0';
      window.setTimeout(function () { item.remove(); }, 220);
    }, 5000);
  }

  function nombreLignes() {
    return document.querySelectorAll('.cart-table tbody tr').length;
  }

  function viderPanierSiNecessaire() {
    if (nombreLignes() === 0) {
      window.location.reload();
    }
  }

  function retirerLigne(id) {
    const ligne = document.getElementById('row-' + id);
    if (!ligne) return;

    ligne.style.transition = 'opacity 180ms ease, transform 180ms var(--ease-out)';
    ligne.style.opacity = '0';
    ligne.style.transform = 'translateX(-8px)';
    window.setTimeout(function () {
      ligne.remove();
      viderPanierSiNecessaire();
    }, 190);
  }

  $(document).on('click', '.PlusProducts', function (event) {
    event.preventDefault();
    var id = $(this).attr('data-id');
    if (id === '') return;

    $.post('/Panier/PlusProduct', { id: id }, function (data) {
      if (Number(data.ct) === 1) {
        signaler(document.getElementById('quantite_' + id), data.Quatite);
        const totalLigne = document.getElementById('total_' + id);
        if (totalLigne) signaler(totalLigne, montant(data.TotalRow));
        const quantiteRelue = document.getElementById('rquantite_' + id);
        if (quantiteRelue) quantiteRelue.textContent = data.Quatite;
        signaler(document.getElementById('totalapayer'), montant(data.Total));
        rafraichirCompteurDepuisServeur();
      } else {
        if (data.Total !== undefined) {
          signaler(document.getElementById('totalapayer'), montant(data.Total));
        }
        bandeau(data.message || 'Stock maximum atteint pour cet article.', true);
      }
    }).fail(function () {
      bandeau('La mise à jour du panier a échoué. Rechargez la page.', true);
    });
  });

  $(document).on('click', '.MinProducts', function (event) {
    event.preventDefault();
    var id = $(this).attr('data-id');
    if (id === '') return;

    $.post('/Panier/MinusProduct', { id: id }, function (data) {
      signaler(document.getElementById('totalapayer'), montant(data.Total));

      if (Number(data.ct) === 1) {
        signaler(document.getElementById('quantite_' + id), data.Quatite);
        const totalLigne = document.getElementById('total_' + id);
        if (totalLigne) signaler(totalLigne, montant(data.TotalRow));
        const quantiteRelue = document.getElementById('rquantite_' + id);
        if (quantiteRelue) quantiteRelue.textContent = data.Quatite;
      } else {
        retirerLigne(id);
      }

      rafraichirCompteurDepuisServeur();
    }).fail(function () {
      bandeau('La mise à jour du panier a échoué. Rechargez la page.', true);
    });
  });

  $(document).on('click', '.RemoveLink', function (event) {
    event.preventDefault();
    var id = $(this).attr('data-id');
    if (id === '') return;

    $.post('/Panier/RemoveProduct', { id: id }, function (data) {
      signaler(document.getElementById('totalapayer'), montant(data.Total));
      retirerLigne(id);
      rafraichirCompteurDepuisServeur();
    }).fail(function () {
      bandeau('Le retrait de cet article a échoué. Rechargez la page.', true);
    });
  });

  /* Le nombre d'articles du bandeau reste juste : on additionne les quantités affichées. */
  function rafraichirCompteurDepuisServeur() {
    if (!document.querySelector('.cart-table')) return;

    var total = 0;
    document.querySelectorAll('[id^="quantite_"]').forEach(function (element) {
      total += parseInt(element.textContent, 10) || 0;
    });
    mettreAJourBadge(total);
  }

  rafraichirCompteurDepuisServeur();
})();
