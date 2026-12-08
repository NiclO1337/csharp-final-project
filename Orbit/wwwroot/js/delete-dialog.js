// "Delete card?" as a dialog on the card list. Without JavaScript the Delete link opens the confirmation page instead,
// and the dialog posts to the same place, so the server side is the same. Needs Bootstrap's script (layout).
// All text comes from the page; the question is set with textContent, never innerHTML (X5).
(() => {
  "use strict";

  const dialog = document.getElementById("delete-dialog");
  if (!dialog || !window.bootstrap) {
    return; // no cards on the page, or Bootstrap didn't load: the links keep opening the confirmation page
  }

  const form = dialog.querySelector("[data-delete-form]");
  const question = dialog.querySelector("[data-delete-question]");
  const cancel = dialog.querySelector("[data-delete-cancel]");
  const modal = bootstrap.Modal.getOrCreateInstance(dialog);
  let openedFrom = null;

  // One listener for all Delete links (event delegation)
  document.addEventListener("click", (event) => {
    const link = event.target.closest("[data-delete-link]");
    if (!link) {
      return;
    }

    event.preventDefault();
    openedFrom = link;
    form.action = link.href; // the same address the confirmation page posts to: /Cards/Delete/5
    question.textContent = link.dataset.question;
    modal.show();
  });

  // Start on Cancel: the safe choice, so Enter or Space by mistake doesn't delete
  dialog.addEventListener("shown.bs.modal", () => cancel.focus());

  // Back to the Delete link that opened the dialog, so keyboard users keep their place in the list
  dialog.addEventListener("hidden.bs.modal", () => openedFrom?.focus());
})();
