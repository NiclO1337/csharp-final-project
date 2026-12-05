# Info Page ("How it works") — Draft Content (English)

> Draft for the public "How it works" page (M9). Tone: friendly, slightly playful, works for both kids and adults. **Built in step 20b (2026-12-04)** as localized views (§16 #52): `Orbit/Views/HowItWorks/Index.cshtml` (English) and `Index.sv.cshtml` (Swedish draft, reviewed in step 35). Text changes now go into those two views; keep them in step.
> Numbers come from our simulations at about 85% correct answers (see `docs/science-research.md`). Orbit names follow the names in `docs/PROJECT_CONTEXT.md` §5 (confirmed, §16 #24); update this file if they change. In the views, every number that is a setting (intervals, goal limits, round size, day start, reviews per card) comes from `HowItWorksViewModel`, never typed in.

---

## 🧠 Why this works

Your brain is great at forgetting. That's a feature, not a bug: it throws away what it doesn't think you need. The trick is to convince it that a fact *matters*. Science has found two ways that work better than anything else:

1. **Testing yourself** beats re-reading. Every time you dig a fact out of your memory, the path to it gets stronger. *(Roediger & Karpicke, 2006)*
2. **Spreading it out** beats cramming. Reviewing something just as you're about to forget it makes the memory last longer each time. *(Cepeda et al., 2008)*

A big 2013 review of ten popular study techniques found that these two were the only ones rated "high utility". Highlighting and re-reading didn't make the cut. *(Dunlosky et al., 2013)*

Orbit does both for you, automatically.

### The forgetting curve
*(Chart idea: a curve that drops steeply during the first day, then flattens; each review "bumps" it back up and makes the next drop slower.)*

In the 1880s Hermann Ebbinghaus memorised lists of nonsense syllables and measured how fast he forgot them. Most forgetting happens within the first day. That's why your first review comes the very next day. In 2015, researchers repeated his experiment and got the same result. *(Murre & Dros, 2015)*

---

## 🛰️ How your Learn-atunities travel

Every card orbits you. Each time you remember it, it moves to a wider orbit and takes longer to come back. This idea comes from the **Leitner system**, invented by Sebastian Leitner in 1972 with real cardboard boxes.

| Orbit | You'll see the card again in… |
|-------|-------------------------------|
| 🚀 Launch Pad | 1 day |
| 🌍 Low Orbit | 3 days |
| 🛰️ High Orbit | 1 week |
| 🌙 The Moon | 2 weeks |
| 🔴 Mars | 1 month |
| 🪐 Jupiter | 3 months |
| ⭐ | **Mastered!** Correct after 3 months → the card becomes a star in your Constellation |

- **Got it right?** The card moves out one orbit and waits longer next time.
- **Got it wrong?** No drama. You'll see the right answer, gravity pulls the card back **one** orbit, and it visits you again **tomorrow**. Get it right then and it's back on track.
- **Why not straight back to the launch pad?** You already knew it once, and relearning is much faster than learning from scratch. Ebbinghaus called this "savings".
- **Small random shuffle:** longer trips get nudged a day or so earlier or later. That way, 30 cards you made on the same evening don't all come back on the same day.

### ⭐ Your Constellation
When you get a card right after a 3-month trip, you've truly learned it. It becomes a star in your Constellation, so your daily time goes to things you're still learning. You can practise your stars whenever you like, and if one has faded, you can send it back into orbit. It restarts at High Orbit (1 week), not from the launch pad.

---

## 🎯 Today's mission

You don't have to decide how many cards to do. Your daily mission adjusts itself to how you use Orbit:

- It looks at **how many cards you've added over the last two weeks**.
- Every new card means roughly **10 short reviews** over the following months, so your mission grows as you add more.
- Your mission is always **between 10 and 50 cards**, in steps of 5. Fewer than 10 and there's barely anything to practise. More than 50 a day becomes hard to actually learn.
- You play in **rounds of 5 cards**. Stop after any round; whatever is left waits for you tomorrow.
- A new day starts at **04:00**, so a late-night session still counts as the same day.

### 🛋️ The waiting room
New cards don't jump into your day straight away. They wait in a waiting room and launch when there's space in your mission.

- **Lots of reviews today?** New cards wait a little longer. Reviews come first, because those are memories you've already started building.
- **A calm day?** New cards launch.
- **Created 50 cards in one evening?** Great! They'll launch gradually, so you never wake up to a mountain.

### 😴 Missed a day? No problem.
Nothing piles up in your face. Cards that didn't fit simply move to the next day. The cards that need you most come first (recent mistakes and newer cards), and long-term cards can easily wait a few days without you forgetting them. There are no streaks to break and no guilt.

### ➕ Want to do more?
Mission complete and still have energy? Choose:
- **Bonus round:** 5 more cards: first any reviews that didn't fit today, then new cards from your waiting room. New cards come back tomorrow and in the following days, so you can launch **up to half your daily mission in extra new cards per day** (for example 15 extra if your mission is 30). It keeps tomorrow-you happy.
- **Practise your stars:** 10 random cards from your Constellation, just for fun. They don't change anything.

**Why can't I practise cards that are still in orbit?** Because the waiting is part of the magic. Remembering a card *right* when it's starting to fade is what makes the memory stronger. Practising it early makes the next real review too easy, and an easy review teaches your brain less. Want to do more? Take a bonus round instead.

---

## 💡 Tips for the best experience

### How many cards should I add?
| If you add about… | After a few months you'll review about… | Good for |
|-------------------|------------------------------------------|----------|
| 1 card a day | ~10 cards a day (about 5 minutes) | A relaxed habit |
| 2 cards a day | ~20 cards a day | Steady progress |
| 3 cards a day | ~30 cards a day | Studying for something specific |
| 5 cards a day | ~50 cards a day (the maximum) | Exam season, intense language learning |
| More than 5 a day | Still 50; extra cards wait their turn | Building a stock of cards for later |

The first few weeks are always lighter, because the outer orbits haven't filled up yet.

### Do's ✅
- **One fact per card.** "Capital of Australia?" is a better card than "Tell me everything about Australia".
- **Choose typed answers when you can.** Writing the answer yourself makes memories stronger than picking from a list. Multiple choice is still great for getting started. *(Kang, McDermott & Roediger, 2007)*
- **Read the right answer when you miss.** Seeing the correct answer right away is part of how learning works.
- **Come back most days.** Even one round of 5 is better than one long session a week.
- **Add cards little and often.** A few cards a day gives you a smoother ride than 100 cards once a month.

### Don'ts ❌
- **Don't cram.** Doing a whole week in one night feels productive, but spreading it out beats it every time.
- **Don't add more than you can handle.** Every new card is a small promise to review it about 10 more times over the next months.

---

## ⚖️ Honest pros and cons

| 👍 Pros | 👎 Cons |
|--------|--------|
| Backed by more than 100 years of memory research | Works best with a regular habit (most days) |
| You only review what you're about to forget, so no wasted time | Great for facts, words and definitions; less suited to deep understanding of big topics |
| Adapts to how much you add | New cards come back often during their first week, so adding many at once makes the next days busier |
| Mistakes are part of the plan, not a failure | Mastery takes time: a card needs about 5 months of correct reviews to become a star |

---

## 📚 Sources
- Ebbinghaus, H. (1885). *Über das Gedächtnis.*
- Murre & Dros (2015). Replication and Analysis of Ebbinghaus' Forgetting Curve. *PLOS ONE.*
- Leitner, S. (1972). *So lernt man lernen.*
- Roediger & Karpicke (2006). Test-Enhanced Learning. *Psychological Science.*
- Cepeda et al. (2008). Spacing effects in learning. *Psychological Science.*
- Karpicke & Roediger (2007). Expanding retrieval practice… *JEP: LMC.*
- Kang, McDermott & Roediger (2007). Test format and corrective feedback… *European Journal of Cognitive Psychology.*
- Dunlosky et al. (2013). Improving Students' Learning With Effective Learning Techniques. *PSPI.*
