Code is good only if it meets its requirements; by default that means minimizing maintenance cost through readable, consistent code. Task solutions stop being accepted January 4, when course project requirements arrive.



Code Quality Depends on Requirements

Carmack's fast inverse square root from Quake III looks unreadable but was excellent: it solved its performance problem better than anyone thought possible.

Computes the inverse square root of a 32-bit float without division, used to normalize vectors for geometry and lighting

Still relevant for low-power, battery-run microcontrollers

Common quality ideals fail under some requirements: readability conflicts with IP protection via deliberate obfuscation; speed conflicts with constant-time processing against timing attacks.

Magic values are bad for maintenance and security (hard-coded keys, passwords) but can help performance.

Any experienced engineer can find flaws in any code by inventing requirements; there is no universally ideal code.

In most projects the key requirement is minimizing maintenance cost, since requirements change as understanding and user feedback grow.

Engineers used to be the main source of complexity; now AI often is, generating new code instead of reusing project or library code.



Guidelines and Violations

Guidelines make code look written by one person, avoiding fights over individual habits and style.

Violating guidelines: do it only if clearer for the average engineer, encapsulate the violation (e.g. facade), and discuss it with colleagues.

Example: keep a well-known legacy name that is easy to search, even if it breaks naming rules

Naming is a core engineering responsibility; object models depend on the domain (traffic system cars have no wheels, a parts shop may have no car object).



Language-Agnostic Naming Rules

Use only the 26 English letters, digits, punctuation and language symbols in all code, including comments and string literals.

Reasons: global teams, audits like Visa's, production servers lacking extended fonts

UI text belongs outside code: separate presentation from logic (MVC, MVVM, MVP) and extract strings for translation.

No transliteration; use simple English words and simple grammar.

Avoid name hiding with framework identifiers like list; only acceptable when a constructor argument shadows a field, disambiguated with this/self.

Classes are nouns or noun phrases; methods are verbs (e.g. CreateMessage).



File Layout and Formatting

One top-level type per file, file named after the type, with the proper extension (cs, js/mjs, ts).

Folder nesting should match namespaces, especially in C# where it is not enforced.

Separate members with exactly one empty line; never put empty lines inside a method.

Needing one means the method is too large and should be split (low coupling, high cohesion)

Indent with four spaces, not tabs; inconsistent formatting creates noisy commit history.



Course Logistics

From January 4, task solutions (including optional) are no longer accepted; project requirements are released then, with four weeks to implement.

Individual project is the most important grading factor, alongside tasks, optional tasks, activity and helping others.

Four tasks are out; the first can be optimized significantly, the second has detailed notes in the main channel.

Tomorrow's session covers C#; JavaScript group invited too. JavaScript topics start next week.



Next Steps

(Speaker 1) Post today's text summary in the chat channels

(Speaker 1) Share obfuscation code examples in the practice channel

(Speaker 1) Present useful coding heuristics next week, including notes on code comments

(Speaker 1) Explain in detail why empty lines inside methods are bad, next Friday

(Trainees) Remind the instructor to cover code comments next week

(Trainees) Submit task solutions before January 4
