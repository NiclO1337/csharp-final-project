// Card form (Create and Edit pages). Display only: shows the wrong options only for multiple choice, adds and removes
// option fields, and counts the question's characters. The server still checks everything (§6), and without
// JavaScript the form works as plain HTML (all fields shown, buttons and counter stay hidden).
// All text comes from the page (translated by the server); this file has none of its own.
(() => {
  "use strict";

  const form = document.querySelector("[data-card-form]");
  if (!form) {
    return;
  }

  setUpCounters(form);

  const options = form.querySelector("[data-options]");
  if (options) {
    setUpOptions(options);
    setUpTypeChoice(form, options);
  }

  // "32 / 300" under a field with a maxlength, and a message when the limit is reached
  function setUpCounters(container) {
    for (const counter of container.querySelectorAll("[data-counter-for]")) {
      const field = document.getElementById(counter.dataset.counterFor);
      if (!field) {
        continue;
      }
      const limit = container.querySelector(`[data-limit-for="${field.id}"]`);

      const update = () => {
        counter.textContent = `${field.value.length} / ${field.maxLength}`;
        if (limit) {
          // Changed only when the state changes, so a screen reader reads it once, not on every key press
          const message = field.value.length >= field.maxLength ? limit.dataset.limitMessage : "";
          if (limit.textContent !== message) {
            limit.textContent = message;
          }
        }
      };
      field.addEventListener("input", update);
      update();
      counter.hidden = false;
    }
  }

  // The server renders one field per allowed option. Show the filled-in ones (at least one); "Add option" shows the
  // next, "Remove" moves the values below it up one field, so the filled-in fields always come first
  function setUpOptions(fieldset) {
    const rows = [...fieldset.querySelectorAll("[data-option]")];
    const inputs = rows.map((row) => row.querySelector("input"));
    const addButton = fieldset.querySelector("[data-add-option]");

    const lastFilled = inputs.findLastIndex((input) => input.value.trim() !== "");
    // -1 when none is filled in (a new card): still show one field
    let shown = Math.max(1, lastFilled + 1);

    function render() {
      rows.forEach((row, index) => {
        row.hidden = index >= shown;
        // One field is the minimum for multiple choice, so it can't be removed
        row.querySelector("[data-remove-option]").hidden = shown === 1;
      });
      addButton.hidden = shown >= rows.length;
    }

    // The server's messages belong to the field they were shown under; after values move they would point at the
    // wrong field, so they are cleared (the server checks again on save)
    function clearMessages() {
      for (const message of fieldset.querySelectorAll(".field-validation-error")) {
        message.textContent = "";
      }
      for (const input of inputs) {
        input.classList.remove("input-validation-error");
      }
    }

    addButton.addEventListener("click", () => {
      shown += 1;
      render();
      inputs[shown - 1].focus();
    });

    rows.forEach((row, index) => {
      row.querySelector("[data-remove-option]").addEventListener("click", () => {
        for (let i = index; i < shown - 1; i += 1) {
          inputs[i].value = inputs[i + 1].value;
        }
        inputs[shown - 1].value = "";
        shown -= 1;
        clearMessages();
        render();
        // Keyboard focus would be lost with the hidden row: put it on the field that took the removed one's place
        inputs[Math.min(index, shown - 1)].focus();
      });
    });

    render();
  }

  // Create page: the options only for the type that uses them (the fields keep their values; the server ignores them
  // for a typed answer)
  function setUpTypeChoice(container, fieldset) {
    const choices = container.querySelectorAll("[data-type-choice]");
    if (choices.length === 0) {
      return; // Edit page: the type is fixed, and the options are only there for multiple choice
    }

    const update = () => {
      const chosen = container.querySelector("[data-type-choice]:checked");
      fieldset.hidden = chosen?.value !== fieldset.dataset.shownFor;
    };
    for (const choice of choices) {
      choice.addEventListener("change", update);
    }
    update();
  }
})();
