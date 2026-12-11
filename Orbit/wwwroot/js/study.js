// Study page (M6): gets a round from the study API, shows one card at a time, posts each answer and shows the server's
// verdict. The server decides everything (R21): correct or not, the new orbit, the date and the progress. This file
// only shows what it says. All text comes from the page (translated by the server); card text and answers are put on
// the page with textContent only, never innerHTML (X5).
(() => {
  "use strict";

  const page = document.querySelector("[data-study]");
  if (!page) {
    return;
  }

  const texts = page.dataset; // data-text-progress → texts.textProgress
  const mode = page.dataset.mode;
  const token = page.querySelector('input[name="__RequestVerificationToken"]').value;
  const orbits = [...page.querySelectorAll("[data-orbits] li")].map((item) => ({
    name: item.dataset.name,
    interval: item.dataset.interval,
  }));

  const find = (selector) => page.querySelector(selector);
  const ui = {
    header: find("[data-study-header]"),
    progressText: find("[data-progress-text]"),
    stop: find("[data-stop]"),
    segments: find("[data-segments]"),
    message: find("[data-message]"),
    card: find("[data-card]"),
    roundLabel: find("[data-round-label]"),
    cardType: find("[data-card-type]"),
    question: find("[data-question]"),
    form: find("[data-answer-form]"),
    answer: find("[data-answer]"),
    check: find("[data-check]"),
    options: find("[data-options]"),
    optionTemplate: find("[data-option-template]"),
    roundPing: find(".orbit-round-ping .orbit-ping"),
    feedbackZone: find("[data-feedback-zone]"),
    feedback: find("[data-feedback]"),
    feedbackRow: find("[data-feedback-row]"),
    ping: find("[data-feedback-row] .orbit-ping"),
    feedbackLabel: find("[data-feedback-label]"),
    feedbackText: find("[data-feedback-text]"),
    iconCorrect: find("[data-icon-correct]"),
    iconWrong: find("[data-icon-wrong]"),
    iconStar: find("[data-icon-star]"),
    next: find("[data-next]"),
    orbitNodes: [...page.querySelectorAll("[data-orbit-node]")],
    orbitStar: find("[data-orbit-star]"),
    orbitLabel: find("[data-orbit-label]"),
    roundComplete: find("[data-round-complete]"),
    roundCompleteTitle: find("[data-round-complete-title]"),
    perfect: find("[data-perfect]"),
    nextRound: find("[data-next-round]"),
    backToMission: find("[data-back-to-mission]"),
  };

  let cards = []; // the current round, in the order the server chose (R13)
  let index = 0; // the card on screen
  let answeredInRound = 0;
  let correctInRound = 0;
  // Today's mission: where this round is in the mission, from the server, so "Round 2 · card 3 of 5" survives leaving the
  // page (R12). Null in bonus rounds and practice, which have no fixed size and so no round number
  let position = null;
  let progress = null; // today's mission, from the server (null in free practice)
  let sending = false;

  // "{0} of {1}" with the values filled in. The result always goes to textContent
  const format = (template, ...values) => template.replace(/\{(\d+)\}/g, (match, i) => values[Number(i)] ?? match);

  ui.answer.addEventListener("input", () => {
    // Empty answers are never sent (R20), so the button only works when there is something to check
    ui.check.disabled = ui.answer.value.trim() === "";
  });

  ui.form.addEventListener("submit", (event) => {
    event.preventDefault();
    submitAnswer(ui.answer.value);
  });

  // One listener for all option buttons (event delegation): the chosen option's text is the answer (R20)
  ui.options.addEventListener("click", (event) => {
    const option = event.target.closest("button");
    if (option) {
      submitAnswer(option.dataset.option, option);
    }
  });

  ui.next.addEventListener("click", () => {
    index++;
    if (index < cards.length) {
      showCard();
    } else {
      finishRound();
    }
  });

  ui.nextRound.addEventListener("click", () => loadRound());

  loadRound();

  async function loadRound() {
    const response = await send(`${page.dataset.roundUrl}?mode=${encodeURIComponent(mode)}`);
    if (!response) {
      return;
    }

    if (response.status === 409) {
      // A bonus round before today's mission is complete (§16 #67)
      showMessage(texts.textFinishMissionFirst);
      return;
    }

    if (!response.ok) {
      showMessage(texts.textError);
      return;
    }

    const round = await response.json();
    cards = round.cards;
    progress = round.progress;
    position = round.roundNumber
      ? { roundNumber: round.roundNumber, firstCardNumber: round.firstCardNumber, roundSize: round.roundSize }
      : null;
    index = 0;
    answeredInRound = 0;
    correctInRound = 0;

    if (cards.length === 0) {
      if (mode === "practice") {
        showMessage(texts.textNoStars);
      } else {
        // Today's mission or a bonus round has nothing left: the server-rendered "Mission complete" page
        window.location.assign(page.dataset.completeUrl);
      }
      return;
    }

    showCard();
  }

  function showCard() {
    const card = cards[index];

    ui.message.hidden = true;
    ui.roundComplete.hidden = true;
    showHeader(false);
    ui.card.hidden = false;
    ui.roundLabel.textContent = position
      ? format(texts.textRound, position.roundNumber, position.firstCardNumber + index, position.roundSize)
      : format(mode === "practice" ? texts.textPracticeCard : texts.textBonusCard, index + 1, cards.length);
    const type = card.type === "MultipleChoice" ? texts.textTypeMultipleChoice : texts.textTypeTypedAnswer;
    // "Multiple choice · Mars, 1 month orbit". Practice cards are stars, not in an orbit
    const orbit = orbits[card.orbit];
    ui.cardType.textContent = mode === "practice" ? type : type + format(texts.textCardOrbit, orbit.name, orbit.interval);
    showOrbitPath(card);
    ui.question.textContent = card.question;

    const isChoice = card.type === "MultipleChoice";
    ui.form.hidden = isChoice;
    ui.options.hidden = !isChoice;
    ui.answer.value = "";
    ui.answer.disabled = false;
    ui.check.disabled = true;
    ui.options.replaceChildren(...card.options.map(createOption));
    ui.feedback.hidden = true;
    ui.feedbackRow.hidden = true;

    updateProgress();
    (isChoice ? ui.options.querySelector("button") : ui.answer).focus();
  }

  // The card's place on the orbit path (decoration; the type line says the same in words). In practice the card is
  // already a star, so every orbit is passed and the star is lit
  function showOrbitPath(card) {
    const isStar = mode === "practice";
    ui.orbitNodes.forEach((node, box) => {
      node.classList.toggle("is-passed", isStar || box < card.orbit);
      node.classList.toggle("is-current", !isStar && box === card.orbit);
    });
    ui.orbitStar.classList.toggle("is-current", isStar);

    const current = ui.orbitNodes[card.orbit];
    ui.orbitLabel.textContent = isStar ? "" : orbits[card.orbit].name;
    ui.orbitLabel.setAttribute("x", current.getAttribute("cx"));
    ui.orbitLabel.setAttribute("y", Number(current.getAttribute("cy")) + 24);
  }

  function createOption(text) {
    const option = ui.optionTemplate.content.firstElementChild.cloneNode(true);
    option.dataset.option = text;
    option.querySelector("[data-option-text]").textContent = text;
    return option;
  }

  // chosenOption: the clicked button for multiple choice, nothing for a typed answer
  async function submitAnswer(answer, chosenOption = null) {
    if (sending || answer.trim() === "") {
      return;
    }

    // Disabled while the answer is on its way, so a second Enter or click can't send it again (the server refuses a
    // double submit too, §16 #66). They stay disabled after the answer: each card is answered once
    sending = true;
    ui.answer.disabled = true;
    ui.check.disabled = true;
    for (const option of ui.options.querySelectorAll("button")) {
      option.disabled = true;
    }

    const card = cards[index];
    const response = await send(page.dataset.answerUrl, {
      method: "POST",
      headers: { "Content-Type": "application/json", RequestVerificationToken: token },
      body: JSON.stringify({ cardId: card.id, mode, answer }),
    });
    sending = false;
    if (!response) {
      return;
    }

    if (response.status === 404 || response.status === 409) {
      // The card can't be answered any more (answered in another tab, or a new day started): ask the server again
      loadRound();
      return;
    }

    if (!response.ok) {
      showMessage(texts.textError);
      return;
    }

    const result = await response.json();
    if (result.progress) {
      progress = result.progress;
    }
    answeredInRound++;
    if (result.correct) {
      correctInRound++;
    }

    updateProgress();
    markOptions(chosenOption, result.correctAnswer);
    showFeedback(card, result);
  }

  // Multiple choice: the right option gets "Correct", a wrong choice gets "Your answer" (phone wireframe)
  function markOptions(chosenOption, correctAnswer) {
    for (const option of ui.options.querySelectorAll("button")) {
      const isCorrect = option.dataset.option === correctAnswer;
      const isWrongChoice = option === chosenOption && !isCorrect;
      option.classList.toggle("is-correct", isCorrect);
      option.classList.toggle("is-wrong", isWrongChoice);
      option.querySelector("[data-option-icon-correct]").toggleAttribute("hidden", !isCorrect);
      option.querySelector("[data-option-icon-wrong]").toggleAttribute("hidden", !isWrongChoice);
      option.querySelector("[data-option-mark]").textContent = isCorrect
        ? texts.textOptionCorrect
        : isWrongChoice
          ? texts.textOptionChosen
          : "";
    }
  }

  // Ping's face for each verdict: the values of PingExpressions (C#), which the CSS uses to show the face
  const pingExpressions = { correct: "happy", wrong: "encouraging", star: "celebrating" };

  // The sentence depends on what the server did with the card: compare its orbit before (round) and after (answer)
  function showFeedback(card, result) {
    let state;
    let text;

    if (result.newlyMastered) {
      state = "star";
      text = texts.textNewStar;
    } else if (result.orbit === null) {
      // Free practice (R16): nothing moves
      state = result.correct ? "correct" : "wrong";
      text = result.correct ? "" : format(texts.textAnswerWas, result.correctAnswer);
    } else if (result.correct) {
      const orbit = orbits[result.orbit];
      state = "correct";
      text = format(result.orbit > card.orbit ? texts.textMovedUp : texts.textStayed, orbit.name, orbit.interval);
    } else {
      state = "wrong";
      text =
        result.orbit < card.orbit
          ? format(texts.textPulledBack, result.correctAnswer)
          : format(texts.textStaysOnLaunchPad, result.correctAnswer, orbits[result.orbit].name);
    }

    ui.feedbackZone.className = `orbit-feedback-zone is-${state}`;
    // The icons are <svg> elements, which have no .hidden property (only HTML elements do), so set the attribute
    ui.iconCorrect.toggleAttribute("hidden", state !== "correct");
    ui.iconWrong.toggleAttribute("hidden", state !== "wrong");
    ui.iconStar.toggleAttribute("hidden", state !== "star");
    ui.ping.dataset.expression = pingExpressions[state];
    ui.feedbackLabel.textContent = state === "wrong" ? texts.textWrong : texts.textCorrect;
    ui.feedbackText.textContent = text;
    ui.feedback.hidden = false;

    // On the last card the button finishes the round instead
    ui.next.textContent = index + 1 < cards.length ? texts.textNextCard : texts.textFinishRound;
    ui.feedbackRow.hidden = false;
    ui.next.focus();
  }

  // Every round ends the same way, with no score (§16 #74); "A perfect round!" only when every card was right.
  // When the last round completes today's mission, the "Mission complete" page is the celebration instead
  function finishRound() {
    if (mode === "today" && progress && progress.remaining === 0) {
      window.location.assign(page.dataset.completeUrl);
      return;
    }

    ui.card.hidden = true;
    ui.roundCompleteTitle.textContent = position
      ? format(texts.textRoundComplete, position.roundNumber)
      : mode === "practice"
        ? texts.textPracticeRoundComplete
        : texts.textBonusRoundComplete;
    // "Perfect" only when the whole round was answered on this visit: the answers from before a break aren't known here
    const wholeRoundThisVisit = !position || position.firstCardNumber === 1;
    ui.perfect.hidden = !wholeRoundThisVisit || correctInRound < cards.length;
    ui.roundPing.dataset.expression = ui.perfect.hidden ? pingExpressions.correct : pingExpressions.star;
    ui.nextRound.textContent = mode === "practice" ? texts.textPracticeMore : texts.textNextRound;
    ui.backToMission.hidden = mode !== "practice";
    ui.roundComplete.hidden = false;
    showHeader(true);
    // Drawn again now that the header shows, so this round's segments fill in where they can be seen
    updateProgress(answeredInRound);
    ui.roundCompleteTitle.focus();
  }

  // The header (title, progress, Stop for now) only between rounds and with a message, never during a round (§16 #80).
  // During a round it is hidden visually only, so screen readers keep the page's <h1>
  function showHeader(isShown) {
    ui.header.classList.toggle("visually-hidden", !isShown);
    ui.progressText.hidden = !isShown;
    ui.stop.hidden = !isShown;
  }

  // Today: the whole mission ("10 of 15" done, one segment per card). Bonus rounds and practice: the current round.
  // newCount: the last answered segments to mark new, so the CSS fills them in one after another (S2b); their order
  // goes into --segment-order for the delay
  function updateProgress(newCount = 0) {
    const done = mode === "today" && progress ? progress.answeredToday : answeredInRound;
    const total = mode === "today" && progress ? progress.answeredToday + progress.remaining : cards.length;

    ui.progressText.textContent = total > 0 ? format(texts.textProgress, done, total) : "";
    ui.segments.replaceChildren(
      ...Array.from({ length: total }, (_, i) => {
        const segment = document.createElement("span");
        segment.className = i < done ? "orbit-segment is-done" : "orbit-segment";
        const order = i - (done - newCount);
        if (order >= 0 && i < done) {
          segment.classList.add("is-new");
          segment.style.setProperty("--segment-order", order);
        }
        return segment;
      }),
    );
  }

  function showMessage(text) {
    ui.card.hidden = true;
    ui.roundComplete.hidden = true;
    showHeader(true);
    ui.message.textContent = text;
    ui.message.hidden = false;
    ui.message.focus();
  }

  // fetch that never throws: a network error shows the error message and gives null
  async function send(url, options = {}) {
    try {
      return await fetch(url, { ...options, headers: { Accept: "application/json", ...options.headers } });
    } catch {
      sending = false;
      showMessage(texts.textError);
      return null;
    }
  }
})();
