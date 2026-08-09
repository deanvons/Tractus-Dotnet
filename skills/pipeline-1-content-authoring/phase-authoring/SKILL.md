# Skill: phase-authoring

> Authors a phase in a learning repo — solutions commit, README, human review, then code.
> Operates inside the learning repo itself. Phase plan and README template are pulled as context.

**Reads:** PROJECT.md · `templates/phase-readme.md` · `content/pool/repos/[repo-name]/phase-plan.md`
**Operates in:** The learning repo (not the content factory)
**Output:** Committed phase branch with SOLUTION + DOCS + FEAT commits

---

## Commit convention

All commits are single-line. No body. Use the prefix that matches the work:

| Prefix | When to use |
|---|---|
| `FEAT:` | New code capability added to the project |
| `REFACTOR:` | Existing code restructured without adding new capability (e.g. replacing raw pointers with smart pointers) |
| `DOCS:` | README written or updated |
| `SOLUTION:` | Solutions to previous phase's challenges and thought pieces |
| `CHORE:` | Build config, .gitignore, tooling, project scaffolding |
| `FIX:` | Correcting a defect in existing code |

**Format:** `PREFIX: short description in plain English`
**Examples:**
- `FEAT: add Organism class with private members and parameterised constructor`
- `SOLUTION: resolve phase-03 challenges and thought pieces`
- `DOCS: add phase-04 README`
- `CHORE: add .gitignore and CMakeLists`

---

## Purpose

This skill operates inside the learning repo. It authors one phase at a time, in a strict
sequence. The sequence is not optional — it exists to ensure that solutions are always
committed before new content is introduced, and that the instructor has reviewed the
README before any code is written.

Read `templates/phase-readme.md` before starting. Every section of the template must be
understood before the README is drafted. The template is the gold standard — follow its
structure exactly, adapt its placeholder language to the phase content.

---

## Step 1 — Branch setup

### If this is Phase 1 — verify main first

Before creating any phase branch, confirm that `main` is in the correct starting state.
`main` is what every student clones — it must compile and run before Phase 1 branches
from it. It is not a phase; it is the project scaffold.

`main` must contain:
- **A runnable program** — compiles cleanly and produces output (a startup message,
  not necessarily "Hello World" — something that identifies the project)
- **Build scaffolding** — CMakeLists.txt, Makefile, or equivalent; .gitignore
- **`.gitignore` must exclude `.claude/` and `CLAUDE.md`** — these are instructor
  tooling and must never be pushed to the student-facing remote
- **`docs/PRD.md`** — student-facing Product Requirement Document derived from the
  PRD section of `phase-plan.md`; committed separately with `DOCS: add PRD`
- **A root `README.md`** (not a phase README) containing:
  - Project brief — what this repo is and what it teaches
  - Prerequisites — compiler version, build tools, any setup required
  - Build and run instructions — exact commands to get from clone to running
  - Branch sequence table — all phases listed from the phase plan, so students
    can see the full learning arc from the start

If `main` does not have these, set them up and commit before proceeding:
```
CHORE: initialise repo with build scaffolding and hello world
DOCS: add root README with project brief and branch sequence
```

### All phases — branch from the previous phase

Create the new phase branch from the correct base (previous phase branch, or `main`
for Phase 1):

```
git checkout -b phase-0N_slug
```

Verify the branch is at the right starting state before proceeding.

---

## Step 2 — SOLUTION commit (skip for Phase 1)

**Resolve the previous phase's challenges and thought pieces before touching anything else.**

This step is mandatory for every phase after Phase 1. Do not draft the new README or write
any feature code until it is done.

**For additive challenges:**
Implement the solution in code. Mark each solution block with a comment that references
the challenge number explicitly — `// SOLUTION (Challenge N):` for a single line, or
`/* SOLUTION (Challenge N): ... */` for anything longer. A student reading the code must
be able to match the solution directly to the challenge that prompted it. The code should
be clean — a solution is teaching material, not just an answer.

**For analytical challenges and thought pieces:**
Both are treated as theoretical questions and resolved together. Write the answers in
the previous phase's README under `## ✅ Solutions to previous challenges and thought
pieces` — one `###` subsection per question, titled by the question or challenge name,
answered in 2–4 sentences. Additive challenges are not listed here — they are resolved
entirely in code. If a thought piece is deferred to a later phase, say so explicitly
and name which phase picks it up.

Commit everything together:
```
SOLUTION: resolve phase-0[N-1] challenges and thought pieces
```

---

## Step 3 — Draft the README

Draft the full phase README following the template in `templates/phase-readme.md`.
Work through every section in order. Do not skip sections — if a section does not apply,
note why (e.g. "The abstraction we earned" → omit if None; "What this phase revealed" →
omit if no friction).

### Formatting rules — mandatory, checked before every commit

These are not style preferences. The README will be structurally broken without them.

**1. Section headers verbatim — emoji and all.**
Every section heading must be copied exactly from the template, including the emoji prefix.
The Table of Contents links use emoji-prefixed anchors — if the heading changes, the anchor
breaks. Do not strip, replace, shorten, or omit any emoji from any section heading. Ever.

Correct:
```
## 🗺️ Contents
## 📍 Branch sequence
## ✅ Solutions to previous challenges and thought pieces
## 💡 Why we made this decision
## 🏆 The abstraction we earned
## 🧑🏻‍🏫 Learning goals
## 🔑 Key concepts
## 🔍 What to notice in the code
## ▶️ Running this branch
## ✏️ Challenges for students
## 💭 Thought pieces for the next branch
```

**2. Branch sequence table — pin the current phase.**
The current phase row must have `📌` prepended to the branch name in backticks:
```
| `📌 phase-03_integer-types` | **current phase** | ... |
```
Every other row uses plain backtick-quoted branch names. The pin must be present. It is
how students orient themselves in the sequence at a glance.

**Pull each section from the phase plan:**

| README section | Source in phase plan |
|---|---|
| Preamble / problem | "The problem" field |
| Branch sequence table | Repo phase list in `repo.md` — mark the current phase row with `📌` prefix on the branch name, e.g. `` `📌 phase-03_topic` `` |
| Solutions to previous challenges and thought pieces | Previous phase's analytical challenges + "Thought pieces for next phase" — one `###` subsection per question |
| Why we made this decision | "The problem" + "What gets added" — explain the design rationale |
| What we built in the previous branch | Previous phase's "What gets added" |
| What we're doing in this branch | "What gets added" |
| The abstraction we earned | "Abstraction earned" field — omit if None |
| Learning goals | Code goals → Apply/Analyse · Thought piece goals → Understand |
| Key concepts | Derive from thought piece goals — one row per concept |
| What to notice in the code | Leave as placeholder — completed after code is written |
| Running this branch | Leave as placeholder — completed after code is written |
| Challenges for students | Draft now — as many as the topic warrants; never pad to reach a target count |
| Thought pieces for the next branch | "Thought pieces for next phase" field |

**On voice — write to the student, not about them:**
The student is the reader. Address them directly in the second person throughout the
README — "you", "your", "you'll notice". Never refer to the student in the third person
("a student who...", "students will find...", "the reader should..."). That framing
addresses an educator standing outside the material, not someone working through it.

Wrong: "A student who has only ever written working code has no practice investigating
misbehaving code."
Right: "If you've only ever written working code, you've had no practice investigating
misbehaving code."

This applies everywhere: the preamble, "Why we made this decision", challenges, thought
pieces, and any inline narrative. The README is a direct conversation with the person
reading it.

**On "The abstraction we earned":**
Only include this section when the phase plan marks it as non-None. Do not invent an
abstraction to fill the section. The phase plan has already made this judgment.

**On learning goals — applied form:**
The phase plan lists goals verbatim from `topics.md`. In the README, express them in the
applied context of this specific project and codebase. Do not copy them word-for-word.
A goal like "Use `std::unique_ptr` as the idiomatic replacement for raw `new`/`delete`"
becomes something like "Use `unique_ptr` to replace the raw `OrganismData*` pointers in
the catalog — so that memory is freed automatically when an organism is removed."

**On Mermaid diagrams:**
Include a Mermaid diagram when a concept is a relationship, hierarchy, ownership
chain, or data flow that prose cannot capture as clearly. The two natural locations
are "Why we made this decision" (for structural or architectural decisions) and
"Key concepts" (when the concepts relate to each other in a way a table misses).
Do not add a diagram just to have one — only when it genuinely replaces a paragraph
of explanation. Use `flowchart`, `classDiagram`, or `sequenceDiagram` as appropriate.

**On challenges:**
The number of challenges is dictated by the topic, not by a target count. A narrow topic
may warrant two challenges; a rich one may warrant five. Do not pad to reach a number and
do not cut a genuine challenge to stay under one. Start from the goals and ask what a
student needs to do or think through to demonstrate understanding — that determines the count.

Mix analytical (think and explain) with additive (extend the code).
- Analytical: a question that requires understanding, not just doing
- Additive: a small extension that fits within the abstraction level of this phase
- At least one challenge should surface a design tension or point toward the next phase's problem

**On scope — no silent forward references:**
Challenges and additive exercises must only use concepts from phases already delivered
(main through the current phase). Do not write a challenge that requires knowledge of a
type, pattern, or language feature that has not yet been introduced — even implicitly.
A student attempting the challenge should be able to complete it with what they know now.

Thought pieces are intentionally forward-looking — they seed the next phase's problem
and may look one phase ahead. They must not jump two or more phases forward without
explicitly naming the phase that will cover it ("this question is answered in Phase N").

If a challenge or thought piece genuinely needs to reference something further ahead,
state that explicitly in the challenge text — name what is coming and frame it as a
preview, not a requirement. Silent forward references are never acceptable: if a student
encounters a concept they have not seen yet, they are either confused or misled.

Commit the README:
```
DOCS: add phase-0N README
```

---

## Step 3b — README self-check

Before presenting the README for review, run through this checklist in full.
This is mandatory — do not skip any item.

**Formatting:**
- [ ] Every section heading matches the template exactly, emoji included
- [ ] The branch sequence table has `📌` on the current phase row and nowhere else
- [ ] The Table of Contents links match the headings (emoji and all)

**Coverage — pull Code goals and Thought piece goals from `phase-plan.md`:**
- [ ] Every **code goal** appears in the Learning goals section under Apply or Analyse
- [ ] Every **thought piece goal** appears under Understand, or is explicitly covered in
      "Why we made this decision", the key concepts table, or an analytical challenge

**Voice:**
- [ ] README addresses the reader as "you" throughout — no third-person "a student", "students", or "the reader"

**Scope — no silent forward references:**
- [ ] Every challenge uses only concepts from phases already delivered (main → current)
- [ ] Thought pieces look at most one phase ahead; any further reference names the phase
      that will cover it
- [ ] No challenge or thought piece silently assumes knowledge not yet introduced

If anything is missing or misformatted, fix it and update the commit before proceeding.
Do not rely on the instructor to catch formatting errors — the README must be correct
before it is presented.

---

## Step 4 — Human review

**Do not write any feature code until the instructor has confirmed.**

Present the README to the instructor. Ask:
- Does the README accurately represent what this phase builds?
- Are the challenges well-calibrated — not trivial, not beyond the phase's scope?
- Any adjustments before coding starts?

Incorporate feedback, then update the DOCS commit if needed.

---

## Step 5 — Code the phase

Implement the code additions described in the phase plan's "What gets added" field.
The phase plan's **code goals** are the definitive list of what must be expressed in code.
Every code goal should be visible and readable in this phase's codebase.

**Rules for code in learning repos:**
- Code is teaching material. Every non-obvious line should make sense to a reader who
  has only seen the previous phase. Do not write code the README does not explain.
- Add `// NOTE:` comments where something would otherwise be surprising or easy to miss.
  Do not over-comment — trust the README for explanation, use comments only for local
  callouts at the point of interest.
- **Any comment longer than one line must use block comment syntax (`/* ... */`) so it
  can be collapsed in the IDE.** Multiple `//` lines cannot be folded and clutter the
  reading experience. Single-line callouts may use `//`. Everything else uses `/* */`.
- Keep the code as simple as the goals allow. Elegance is good; premature complexity is not.
- If a phase deliberately introduces unsafe or problematic code (e.g. the raw pointer phase),
  add `// DELIBERATE:` comments marking the intentional defects. Make the problem visible.
  If the deliberate explanation is more than one line, use `/* DELIBERATE: ... */`.
- If the codebase contains tooling or scaffolding that is **not** a learning goal for this
  phase (build system files, config, package manifests), acknowledge it with one sentence
  in the README — name what it is and point to where it will be covered properly, or note
  explicitly that it is out of scope for this repo. Do not ignore it (students will see it)
  and do not turn it into a lesson (it is not one for this phase).

Commit in logical units — one commit per coherent addition, not one commit per file:
```
FEAT: add Organism class with private members and const accessors
FEAT: add static instance counter and demonstrate class-level state
```

For phases that are primarily refactoring existing code:
```
REFACTOR: replace raw OrganismData* pointers with unique_ptr throughout catalog
```

---

## Step 6 — Complete the README

With the code written, complete the sections left as placeholders:

**"What to notice in the code"** — file by file, point to the specific lines or patterns
that carry the lesson. Reference actual file paths. One to three sentences per file.
Do not paste code into the README — point students to the codebase.

**"Running this branch"** — exact commands to build and run. Include any prerequisites
or environment setup specific to this phase.

Update and commit:
```
DOCS: complete phase-0N README with code references and run instructions
```

---

## Step 7 — Final check

Before considering the phase done:

- Every section heading in the README matches the template exactly — emoji included
- The branch sequence table has `📌` on the current phase row and nowhere else
- Every **code goal** from the phase plan is expressed in the code and referenced in
  "What to notice in the code"
- Every **thought piece goal** is covered in the README narrative, key concepts table,
  "Why we made this decision", or an analytical challenge
- The "Thought pieces for the next branch" section has 2–4 genuine open questions
- The branch compiles and runs cleanly
- Commit history is clean: SOLUTION → DOCS → FEAT(s) → DOCS (completion)
