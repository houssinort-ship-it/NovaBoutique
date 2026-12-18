/**
 * Confirmation en deux temps pour la suppression d'un rôle.
 * Le premier clic affiche « Confirmer ? », le second valide, « Non » revient en arrière.
 */
function confirmDelete(uniqueId, isDeleteClicked) {
  var deleteSpan = 'deleteSpan_' + uniqueId;
  var confirmDeleteSpan = 'confirmDeleteSpan_' + uniqueId;

  if (isDeleteClicked) {
    $('#' + deleteSpan).hide();
    $('#' + confirmDeleteSpan).show();
  } else {
    $('#' + deleteSpan).show();
    $('#' + confirmDeleteSpan).hide();
  }
}
