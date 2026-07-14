# Branch Structure

## Public Branches

### master

- This is the primary development branch.
- Despite this branch not being lockstep with production, this is the canonical branch.
- All normal development by default targets `master`, or as you will push to it, `refs/for/master`.
- Features merged into `master` may be announced in `#upcoming-content`.

## Personal Branches

Branches on your own system are entirely up to you.
So long as when you push, the ancestry is intentional, how you went about it is not remotely our concern.
Ideally, you development targets an up-to-date version of `master`, however part of the workflow includes rebasing your changes onto `master` during merge, so this is hardly a soft requirement.
However, should you neglect to maintain recency with `master`, and find yourself in a merge conflict, you will be expected to resolve it. Maintainers can assist if they like.

# General Branch Naming

As mentioned in branch structure, personal branches are entirely up to you.
So long as you do not mess up your own history and push unintentional changes, you are free to name your branches as you see fit.
However, should you not know better and desire some advice on branching, we recommend you name, and make branches _before_ you start working on a change.
Generally speaking a name should be descriptive enough to remind you oh what a branch was for at a glance.
If you enjoy organization, or know you will have a large sum of branches, you may organize them into a hierarchy. A `/` will be treated as a directory separator, and branches will be sorted accordingly. This can be used in many ways, and you should use a format that works for you.
Example of branches utilizing a hierarchy:

- `prototyping/pocketwatch`
- `prototyping/foldedsuits`
- `largesystems/hurricanes`
- `silly/gofish`
- `silly/terrariastylegolf`
- `silly/vibrationaccentfrommassagegun`

# Change Guidelines

## General

### Breakdown

- Each commit should represent a change ranging from atomic, up to topical, and no broader.
- Refactors, cleanups, and unrelated fixes belong in separate changes.
- Keep the commit scoped to your change, specifically avoid "might as well while I'm here" inclusions.
- Changes that rely on another change of yours, like adding a feature, and the rework it uses, should maintain the relationship. (Keep them in a branch.)
- Changes that do not have any clear relationship or reasonable explanation should not rely on one or the other. (Not in the same branch.)
- Changes should be without known or in-dismissible fallacy before they will be merged. Should an error be found, you must edit and fix it on the same commit it was introduced.

### Do's and Don'ts

- `Do:` Add a pair of boots to the game in one commit.
- `Do:` Add 6 pairs of boots to the game all in varying colors in one commit.
- `Do:` Go back and edit a mistake you made in a commit you pushed, fix it, and then push the newly edited commit.
- `Do:` Use `git rebase master` when you wish to ensure your change is up to date.
- `Don't:` Rework the Cargo order console UI, and add 6 pairs of boots to the game all in varying colors in one commit.
- `Don't:` Make an addition, realize you need to make a refactor first, perform it and then include the addition as well in the commit.
- `Don't:` Make a commit with an error, and then fix it in a new commit.
- `Don't:` Use `-m` when commiting, it will strip the old ID off the commit and spawn a new review.
- `Don't:` Use `git merge master` when you wish to ensure your change is up to date. It does not update your change, it makes a new one.

## Commit Message

Commit messages should follow the project guidelines:\
The first line should be an overall single sentence overview.\
The second line should be empty.\
The next lines should be an expanded summary. It can be any arbitrary number of lines. A summary is not needed for trivial changes.\
Following the summary, another blank line.\
At the bottom of your message is something called the "trailers", this includes the change ID, the changelog, pre-gerrit-reviews, etc.\
You must add these manually, annotating exactly what users will see when they open the in-game changelog.\
They must always be at the very bottom of your commit message, with no blank lines underneath them.

The following two are examples of commits in the expected format:

```
Added the broker role

The broker role is a new job where you facilitate transactions between command
and cvivilians. This introduced the `OpenTab` system for their function of
offering loans or disadvantageous deals.
There is a very rare game event that can fire that will admonish the broker of
their alignment, albeit keeping them nonviolent, where they are encouraged to
make a deal with a syndicate agent.
Added a component that can be prototyped to cause any punk equipment to always
land on black on spawn on said entity. It is currently used to make the brokers
punk jacket always spawn sleek black.

Change-Add: Added broker role.
Change-Add: Added brokter summon button in bounty app on PDAs.
Change-Tweak: Made punk jacket always spawn black on broker.
Change-Id: I1441bf7b5ef2125334a9d9dbbbfdaa259b905e9d
```

```
Fixed spawn item check having wrong enum value

Change-Fix: Nuked admin-spawn exploit.
Change-Id: I374b9a0bb077852ba091680b225c54d94419e4f0
```

## Review

### General expectations

- Every commit is a change that will be reviewed.
- A change is not considered ready while marked **Work In Progress**.
- Maintainers may request a change be split if it becomes too large or covers multiple topics.
- Maintainers may request changes be squashed if there are redundant or noncompliant commits.
- A change must pass all `Submit Requirements` before it may be merged. `Submit Requirements` is dynamic according to factors.
- Attempting to bypass any requirement by hastening its merge before the requirement has a chance to be applied is grounds for immediate ban from the repo.

### Labels

Labels are effectively review for your initial understanding. Different labels may have different scales of values all of which have different meaning.
The following are the labels and their scores at the time of writing (Skipping 0 for convenience):

- Code-Review: Anyone may vote -1-+1, but only maintainers may vote from -2+2
  - -2: Blocks a change, as it is fundamentally broken and harmful to the code.
  - -1: There are rectifiable issues that shall be addressed.
  - +1: The code is up to snuff looks like, but this isn't my expertise, or I feel someone else should look too.
  - +2: I know what I am doing, this is good and solid, LGTM.
- Content-Review: Only directors may vote -2-+2
  - -2: Blocks a change, as it is fundamentally broken.
  - -1: There are rectifiable issues that shall be addressed.
  - +1: The change is up to snuff looks like, I feel someone else should look too.
  - +2: I know what I am doing, this is good and solid, LGTM.
- Balance-Impact: Anyone may vote this, and doing so adds the Content-Review requirement, which blocks the change until a director votes. If the change affects balance or major gameplay, you are _expected_ to add this label (+1).
  - -+1: This change affects gameplay or something about it in a major way, and will now be reviewed by a director
- Changelog-Bypass: Anyone may use it, but it will only do anything for the owner.
  - -+1: This change has no changes to the actual game itself, thus have no need to enforce a changelog trailer.

# Testing Guidelines

Before uploading a change:

- Building and starting the game must not introduce obvious regressions.
- You must reasonably test out the functionality of your change, including any edits to your change.

## Unit / Integration Tests

Any new non-trivial change that is an addition should include tests alongside it.

## YAML Entity Changes

- Spawn, and test every changed entity.
- Save and load changed entities on a ship.
- Save and load changed entities in an apartment.
- Test all child entities for completeness.

## YAML Recipes

- Test every construction and deconstruction recipe changed.
- Test every valid material combination changed.

## YAML Game Rules

- Start the game rule at least five consecutive times.
- No warnings or errors should appear.

## C# Components

- Test a representative variety of entities using the component.
- Save and load entities using the component.

## C# Systems

Testing requirements depend on the system.
The information about what testing looks like, and any nuance should probably be included in the commit message.
