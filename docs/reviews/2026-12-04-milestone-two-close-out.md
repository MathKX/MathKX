# Milestone two: close-out review

**Date**: 2026-12-04. **Who**: the implementing session (Claude Opus 5.5), for the owner. **What**: what milestone two held, what was built and how it was verified, and what is still open. The milestone was defined in the revised build brief §8 and decision log DL-006, under [`docs/reviews/round-01/`](round-01/). **Not decided yet**: whether milestone two is closed is the owner's call. This review is the evidence for that decision.

## Summary

- **Code**: everything the brief's §8 puts in milestone two is built, tested in CI, and deployed: specs 006 and 008 to 014, PRs 51 to 69.
- **Educator review**:
  - The brief places it before milestone two, and it is still owed.
  - DL-044 let the milestone-two drafts ship first, in five steps.
  - The [review pack](educator-review/2026-12-04-review-pack.md) now gathers everything it covers, with the learner texts in both languages and the questions to answer.
- **Human checks**: every check for a person that milestone one carried forward (DL-041) is still open. Only a person can do them.

## The milestone as planned

| Item (brief §8, DL-006) | Delivered by | Status |
| --- | --- | --- |
| Self-checks with a stated support policy and the three-group summary (F8) | [Spec 006](../../specs/006-self-checks/spec.md), PRs 51 to 57; [spec 013](../../specs/013-equation-checks/spec.md), PR 68, for the equation checks | built; five checks |
| The one-step equations family with balance help | [Spec 008](../../specs/008-one-step-equations/spec.md), PR 62 (lesson); [spec 009](../../specs/009-equations-practice/spec.md), PR 63 ($x + a = b$); [spec 010](../../specs/010-equations-sharing/spec.md), PR 64 ($ax = b$) | built, as a draft (DL-044) |
| **O2**: the missing part to ten, with its own visual model | [Spec 014](../../specs/014-missing-part-to-ten/spec.md), PR 69, with the ten-frame as help | built, as a draft (DL-044) |

### Beyond the plan

These are built too, as drafts under DL-044:
- two-step equations, [spec 011](../../specs/011-two-step-equations/spec.md), PR 65;
- equations with $x$ on both sides, [spec 012](../../specs/012-equations-both-sides/spec.md), PR 66.

Two further pieces of work belong to F9 rather than to this milestone:
- the profile design, PR 58, with the owner's decisions in ADRs 0012 and 0013, PR 60;
- the profile specification, spec 007, PR 61, which is still a draft.

## Verification

- **CI** runs on every pull request:
  - the content check and its tests;
  - the domain and contract tests;
  - the web unit tests and the typecheck;
  - the end-to-end tests on desktop and iPad viewports;
  - a published-service smoke test.
- **Test counts at PR 69**:

  | Suite | Tests |
  |---|---|
  | Content checker | 130 |
  | Domain | 375 |
  | API | 113 |
  | Web | 595 |
  | Playwright | 104, with 6 skipped |

- **Walkthrough**: the self-checks have a hand-run walkthrough on production, [2026-11-19](walkthroughs/2026-11-19-self-checks.md).
- **Not walked through by hand**: the equations and O2 were checked in the browser by the implementing session as part of each pull request, but have no recorded walkthrough.
- **Known flaky tests**, neither caused by this milestone's code paths:
  - the progress replay test, where the date "2 December" can match the sum 2;
  - the iPad test for $ax = b$, which failed once.

## Still open

| Check | Source | Who | Status |
| --- | --- | --- | --- |
| The educator review of everything under DL-044 | Brief §10; DL-044 | An educator | open; the [review pack](educator-review/2026-12-04-review-pack.md) is ready to send |
| Every check carried forward by DL-041: the physical iPad with VoiceOver, the learner session, the "tiervenner" reader, the skill names, and the first contributor | [Milestone one close-out](2026-10-31-milestone-one-close-out.md), "Beyond the milestone" | Owner and others | open |
| The brief also suggests the learner session with equations "after milestone 2" if it did not happen after milestone one | Brief §10 | Owner, with the learner if willing | open |

## Owner decision

The owner has three ways forward:

- **Close milestone two now**, with the educator review and the human checks carried forward, as for milestone one.
  - For: the code is done and deployed.
  - Against: the review was meant to come before this milestone, and every new draft widens what it must cover.
- **Hold the close until the educator review is in.**
  - For: findings land before more content is built on the same models.
  - Against: it waits on a person outside the project.
- **Either way**, the release gates are unchanged:
  - profiles and recovery (F9, spec 007);
  - the owner's own check, before release, of what the law requires of the privacy notice and for learners under 13 (DL-042, item 8). Building F9 does not settle it;
  - iPad checked on actual devices;
  - contribution through review.
