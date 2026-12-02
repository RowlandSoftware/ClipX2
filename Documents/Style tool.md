# Style

Start with overall stats, i.e. percentage of sticky words, percentage of adverbs. Comment on whether the length is sufficient, and do not give stats if too short.
Then commence interactive check, highlighting adverbs, successive sentences starting with the same word (especially pronouns), repeated words too close, etc.

## Passive Voice
- to be + past participle
- not every mention of to be = passive, only pp

## Adverbs
- 'propping up' a weak verb
- especially in speech tags

## Sticky Sentences
- Sentence that contains over 45% glue words - the 200+ most common words in the English language
	- 60% is bad
	- a, an, and, asked, be, by, every, for, from, get, go, have, if, in, is, it, just, like, make, much, new, of, on, said, should, some, that, the, there, think, this, to, was, what, will, with
	- see also "K:\andrew\Development\VisualStudioProjects\ClipX2\Documents\500 words.ods"
- Tool should only highlight sentences long enough for relevant results
- Include in 'overall check' results - count + description or explanation of 45%, 60%

## Overused and Vague words
- Needs list!
- 1. Wishy-washy words. Words like “could,” “might,” and “maybe” are indefinite in their meaning. more, poor, good, excellent, some, large, better, considerable - ambiguous.
- 2. Telling words. Words like "felt," "saw," or "knew," you may be telling instead of showing.
- 3. Intensifiers. "very", "so", "really". See "K:\andrew\Development\VisualStudioProjects\ClipX2\Documents\Instead of 'very'.txt"
- 4. Repeating reverse sentence constructions. E.g. starting three sentences in a row with "-ing" words

## Pronoun Overload
- Total percentage of pronouns in 'overall check' results. If your chapter is 3,000 words, for example, you want your total percentage of pronouns to be somewhere between 4% and 15%. This might be better in stats.
- Initial pronouns. Flag over 30% of sentences starting with a pronoun
- Too many pronouns in succession (unnecessary repetitions)

## Hidden Verbs
- Nominalization - turning verbs into nouns and adding a weak verb in their place
	- e.g. Most common is adding an "-ion" to a verb like "discuss," which becomes "hold a discussion"
	- Analyze — Perform an analysis
	- Decide — Make a decision
    - Review — Perform a review
    - Adjust — Make an adjustment
    - Explain — Offer an explanation
    - Announce — Make an announcement
- Needs POS tagging?

## Clichés
- Needs lists. 3,300 clichés at https://westegg.com/cliche/ (lookup for suspected clichés), pages and pages at https://www.clichelist.net/
- Can we use a web service rather than make ClipX impossibly large? Otherwise, load (not embed) a list, probably compressed, to be unzipped when needed

## Repetition
- words, phrases
- oft-repeated phrases or similar sentence structures. E.g. starting three sentences in your chapter with “Suddenly” or “Before [(s)he|Fred] knew it.” 

## Dialogue Tags
- technically incorrect to use anything but synonyms for said
	- “he smiled,” “she raised an eyebrow,” or any other facial expressions - unless the punctuation clearly separates dialogue from description.
	- distracting alternatives to said, ask (barked, asserted)
	- tag + adverb ("said boldly")

## Overly Complicated Vocabulary
	- "In the near future" = "soon"
    - "In close proximity to" = "near"
    - "A sufficient amount of" = "enough" 
- over-complicated structure e.g.
	-     She felt she would pick up helpful tips from the other waiters she’d be working with.
    -> She felt she would pick up helpful tips from working with the other waiters.

## Internationalisation
Can the rules be encoded e.g. as XML so different languages can be accommodated? Otherwise will have to hardcode for Eng only.