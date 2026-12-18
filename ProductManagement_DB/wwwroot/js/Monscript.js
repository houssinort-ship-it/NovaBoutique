/**
 * Panier en AJAX : une unité de plus, une unité de moins, retrait d'une ligne.
 * Les URL et les identifiants HTML (#totalapayer, #quantite_<id>, #total_<id>) sont ceux des vues Panier.
 */
(function () {
  'use strict';

  var culture = 'fr-TN';

  function formatMontant(value) {
    var nombre = Number(value || 0);
    try {
      return nombre.toLocaleString(culture, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    } catch (error) {
      return nombre.toFixed(2);
    }
  }

  function afficherBandeau(message, estErreur) {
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

  function mettreAJourLigne(data, id) {
    $('#totalapayer').text(formatMontant(data.Total));
    $('#quantite_' + id).text(data.Quatite);
    $('#rquantite_' + id).text(data.Quatite);
    $('#total_' + id).text(formatMontant(data.TotalRow));
  }

  $(document).on('click', '.PlusProducts', function (event) {
    event.preventDefault();
    var recordtoupdate = $(this).attr('data-id');

    if (recordtoupdate !== '') {
      $.post('/Panier/PlusProduct', { id: recordtoupdate }, function (data) {
        if (Number(data.ct) === 1) {
          mettreAJourLigne(data, recordtoupdate);
        } else {
          if (data.Total !== undefined && data.Quatite !== undefined) {
            mettreAJourLigne(
              { Total: data.Total, Quatite: data.Quatite, TotalRow: data.TotalRow },
              recordtoupdate
            );
          }
          afficherBandeau(data.message || 'Stock maximum atteint pour cet article.', true);
        }
      }).fail(function () {
        afficherBandeau('La mise à jour du panier a échoué. Rechargez la page.', true);
      });
    }
  });

  $(document).on('click', '.MinProducts', function (event) {
    event.preventDefault();
    var recordtoupdate = $(this).attr('data-id');

    if (recordtoupdate !== '') {
      $.post('/Panier/MinusProduct', { id: recordtoupdate }, function (data) {
        if (Number(data.ct) === 1) {
          mettreAJourLigne(data, recordtoupdate);
        } else {
          // La dernière unité a été retirée : la ligne disparaît du panier.
          $('#row-' + recordtoupdate).fadeOut('fast', function () {
            $(this).remove();
            window.location.reload();
          });
        }
      }).fail(function () {
        afficherBandeau('La mise à jour du panier a échoué. Rechargez la page.', true);
      });
    }
  });

  $(document).on('click', '.RemoveLink', function (event) {
    event.preventDefault();
    var recordtoupdate = $(this).attr('data-id');

    if (recordtoupdate !== '') {
      $.post('/Panier/RemoveProduct', { id: recordtoupdate }, function (data) {
        $('#row-' + recordtoupdate).fadeOut('fast', function () {
          $(this).remove();
          window.location.reload();
        });
      }).fail(function () {
        afficherBandeau('Le retrait de cet article a échoué. Rechargez la page.', true);
      });
    }
  });
})();
