/**
 * Panier en AJAX : une unité de plus, une unité de moins, retrait d'une ligne.
 * Les quantités et totaux de ligne viennent de la réponse ; le récapitulatif
 * (sous-total, port, remise, total) et le mini-panier sont rafraîchis par `novaCart`.
 */
(function () {
  'use strict';

  function montant(valeur) {
    var nombre = Number(valeur || 0);
    try {
      return nombre.toLocaleString('fr-TN', { minimumFractionDigits: 3, maximumFractionDigits: 3 });
    } catch (error) {
      return nombre.toFixed(3);
    }
  }

  function signaler(element, texte) {
    if (!element) return;
    element.textContent = texte;
    element.classList.remove('is-updated');
    void element.offsetWidth;
    element.classList.add('is-updated');
  }

  function bandeau(message, estErreur) {
    if (typeof window.novaToast === 'function') {
      window.novaToast(message, estErreur);
      return;
    }
    window.alert(message);
  }

  function refreshSummary() {
    if (window.novaCart && typeof window.novaCart.refresh === 'function') {
      window.novaCart.refresh();
    }
  }

  function nombreLignes() {
    return document.querySelectorAll('.cart-table tbody tr').length;
  }

  function viderPanierSiNecessaire() {
    if (nombreLignes() === 0) {
      // Dernière ligne retirée : on recharge pour afficher l'état « panier vide ».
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
      } else {
        bandeau(data.message || 'Quantité maximale atteinte pour cet article.', true);
      }
      refreshSummary();
    }).fail(function () {
      bandeau('La mise à jour du panier a échoué. Rechargez la page.', true);
    });
  });

  $(document).on('click', '.MinProducts', function (event) {
    event.preventDefault();
    var id = $(this).attr('data-id');
    if (id === '') return;

    $.post('/Panier/MinusProduct', { id: id }, function (data) {
      if (Number(data.ct) === 1) {
        signaler(document.getElementById('quantite_' + id), data.Quatite);
        const totalLigne = document.getElementById('total_' + id);
        if (totalLigne) signaler(totalLigne, montant(data.TotalRow));
        const quantiteRelue = document.getElementById('rquantite_' + id);
        if (quantiteRelue) quantiteRelue.textContent = data.Quatite;
      } else {
        retirerLigne(id);
      }
      refreshSummary();
    }).fail(function () {
      bandeau('La mise à jour du panier a échoué. Rechargez la page.', true);
    });
  });

  $(document).on('click', '.RemoveLink', function (event) {
    event.preventDefault();
    var id = $(this).attr('data-id');
    if (id === '') return;

    $.post('/Panier/RemoveProduct', { id: id }, function () {
      retirerLigne(id);
      refreshSummary();
    }).fail(function () {
      bandeau('Le retrait de cet article a échoué. Rechargez la page.', true);
    });
  });
})();
