# Phase README — [Phase Title]

> **Phase [NN] — [Topic Title]** | [Repo Name] · [Bootcamp Name]

[One-line summary of what this phase introduces.]

[Preamble — two paragraphs max. What problem does this phase solve? Why does it exist at this point in the sequence? What would break or feel wrong if we skipped it?]

> **A note on scope.** [Optional. Use when the phase is narrower than it looks — set expectations early so students don't wonder why something wasn't covered.]

---

## 🗺️ Contents

- [Branch sequence](#-branch-sequence)
- [Solutions to previous challenges and thought pieces](#-solutions-to-previous-challenges-and-thought-pieces)
- [Why we made this decision](#-why-we-made-this-decision)
- [What we built in the previous branch](#-what-we-built-in-the-previous-branch)
- [What we're doing in this branch](#-what-were-doing-in-this-branch)
- [The abstraction we earned](#-the-abstraction-we-earned)
- [Learning goals](#-learning-goals)
- [Key concepts](#-key-concepts)
- [What to notice in the code](#-what-to-notice-in-the-code)
- [Running this branch](#-running-this-branch)
- [Challenges for students](#-challenges-for-students)

---

## 📍 Branch sequence

| Branch | What it introduces | Abstraction level |
|---|---|---|
| `main` | [base scaffold] | Scaffold only |
| `phase-01_...` | ... | ... |
| `📌 phase-[NN]_[topic]_[detail]` | **[current phase]** | ... |
| `phase-[NN+1]_...` | ... | ... |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from the previous branch are solved in the first commit of this
branch — look for the `SOLUTION:` commit at the top of this branch's git history.
Analytical challenges and thought pieces are answered below.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### [Challenge or thought piece title]

[Answer in 2–4 sentences.]

### [Challenge or thought piece title]

[Answer in 2–4 sentences.]

---

## 💡 Why we made this decision

[The key architectural or design choice this phase makes. One to two sections
max. Each section names the decision and explains why — not just what was
chosen but what the alternatives were and why they were rejected or deferred.]

[If this phase introduces a library or abstraction, this section must answer:
what would we have to write if this did not exist? Use the framing:
"This is plumbing. The library is automating tedious repetition.
Make sure you know what it is doing before you let it."]

[No code blocks in this section. Explain in prose and point students to the
relevant file in "What to notice in the code". Students should read the
codebase — not a copy of it pasted into the README.]

[If the decision involves a relationship, data flow, or structural concept that
is clearer as a picture than as prose, include a Mermaid diagram here.]

```mermaid
[diagram if warranted — delete this block if not]
```

---

## ⏮️ What we built in the previous branch

[One paragraph. What the previous branch left us with — the state of the app
when this branch starts. Write it as a handover note, not a summary of that
branch's README.]

---

## 🎯 What we're doing in this branch

- [Concrete bullet. File or class name where possible.]
- [Concrete bullet.]
- [Concrete bullet.]
- [Concrete bullet.]

---

## 🏆 The abstraction we earned

> [One paragraph, in a blockquote. What did the layering or abstraction introduced
> in this phase actually buy us? Be concrete — name what would be harder, more
> repetitive, or more error-prone without it. This is the payoff paragraph.]

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** [concept] and why it exists.
- **Describe** [behaviour] in plain terms.

### Apply
- **Use** [API / tool / pattern] to [achieve concrete outcome].
- **Build** [small concrete thing] using only what was introduced in this phase.

### Analyze
- **Examine** [code or decision] and identify [what is happening beneath the surface].
- **Compare** [X] and [Y] — when would you choose one over the other?

### Evaluate
- **Assess** [design decision or tradeoff] — what are the costs and benefits?

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **[Concept]** | [One sentence. No jargon.] |
| **[Concept]** | [One sentence.] |
| **[Concept]** | [One sentence.] |

[If the concepts form a hierarchy, ownership chain, or relationship that a table
cannot capture clearly, add a Mermaid diagram below the table.]

```mermaid
[diagram if warranted — delete this block if not]
```

---

## 🔍 What to notice in the code

**[`path/to/File.ext`](path/to/File.ext)**
[What to look at and why. Point to the specific lines or patterns that carry
the lesson. Explain what would look different in a later phase.]

**[`path/to/AnotherFile.ext`](path/to/AnotherFile.ext)**
[Same format. File-by-file. Keep it short — one or two sentences each.]

---

## 🔗 What this phase revealed

[Optional. Use when this phase exposed a gap, friction point, or design tension
with an adjacent system or layer — e.g. a mismatch between what one side needed
and what the other provided. Name the gap and what a better design might look like.
Omit this section if the phase had no such friction.]

> **LEARNING MOMENT:** [Name the gap explicitly. This is teaching content.]

---

## ▶️ Running this branch

```
[Run instructions specific to this repo and tech stack.]
```

[Add any environment variables, prerequisites, or other setup steps specific to
this phase.]

---

## ✏️ Challenges for students

[3–5 challenges. Mix analytical (think and explain) with additive (extend the
code). Analytical challenges are the right place to surface design tensions
as discussion questions.]

**Challenge 1 — Analytical**
[Question that requires understanding, not just doing.]

**Challenge 2 — Analytical**
[Question that requires understanding, not just doing.]

**Challenge 3 — Additive**
[Small extension that fits within the abstraction level of this phase.]

**Challenge 4 — Analytical**
[Question that surfaces a tradeoff or a design decision.]

**Challenge 5 — Additive (stretch)**
[Optional harder extension. Flag it as stretch so students know it goes beyond
the phase scope.]

---

## 💭 Thought pieces for the next branch

[2–4 open questions this phase raises but does not answer. These become the
"Resolving the thought pieces" section of the next branch's README. Write
them as genuine questions, not rhetorical ones.]

1. [Question.]
2. [Question.]
3. [Question.]

---

*Previous branch: [`phase-[NN-1]_...`]*
*Next branch: [`phase-[NN+1]_...`]*