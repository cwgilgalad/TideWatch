<!--
  TideWatch's built-in guide: Investing 101 with Elliott Wave theory, and every feature of the app.
  This file is the ONE source for both apps. docs/guide/make_guide.py turns it into
    - the GUIDE array inside tidewatch-elliott-scanner.html (between the GUIDE:BEGIN / GUIDE:END markers), and
    - TW/source/GuideContent.cs for the Windows app.
  Edit here, run the script, commit all three. Never edit the generated parts by hand.

  Syntax (deliberately small):
    % Part name              starts a new part (shown as a group in the contents)
    # id | Chapter title     starts a chapter; the id is what links and the app use to open it
    ## Heading               a heading inside a chapter
    - text                   a bullet          1. text   a numbered step
    | a | b | c |            a table row; the first row of a table is its header
    > text                   a "Key idea" callout     ! text   a "Caution" callout
    [[try:act|Label]]        a button that does something in the web app (web only)
    **bold**  `mono`         inline
    @web line / @win line    this line belongs to one app only
    {UNI} {EXP} {SRC} {ALT} {LEVELS} {EXPORT} {BATCH} {DATED} {CHAN} {KEYS}   words that differ between the apps
  A blank line ends a paragraph, list, table or callout.
-->

% Start here

# start | Welcome: how to use this guide
TideWatch **ranks stocks by momentum** and **counts their Elliott waves**, so you can study both readings together. Momentum says how a stock has done next to others. The wave count tells you, in plain words, where a pattern says the stock is, where it would be proven wrong, and how that kind of setup has actually done in the past. This guide teaches the ideas behind it from the ground up, then walks through every part of the app. TideWatch and this guide are made by **Varangian Forge**.

It has four parts. You can read it in order, or jump to what you need:
- **Investing 101** covers what a stock, a price chart and a trade are, and the risk habits that matter more than any pattern.
- **Elliott Wave theory** explains the waves, the rules, the guidelines, Fibonacci ratios, and the mistakes people make with them.
- **Using TideWatch** explains the momentum ranking, then goes control by control, and section by section through a result.
- **Putting it together** is a worked session, a practice plan and a glossary.

## The quickest start
1. Leave the data source on **Demo**. It needs no key and no internet, and it makes up realistic price series so you can learn safely.
2. Press the big **Scan** button at the bottom of the left column.
3. Click any card to open its labeled chart and its full analysis.
[[try:demo|Run a demo scan now]]

! **Know this before you trust a signal.** TideWatch tested its own setups on past prices. Its headline pattern, **approaching wave 5, did no better than the market by itself**. A few other kinds did somewhat better, but only on 40 stocks that all survived to today. The numbers are in *Strength and fit*.

! **This guide is education, not financial advice.** Elliott Wave labeling is subjective and easy to fit after the fact. Nothing in TideWatch or in this guide tells you to buy or sell anything. Every result is a starting point for your own thinking, and every decision, and every dollar, is yours.

% Investing 101

# basics | What you are actually buying
## Stocks
A **share of stock** is a small piece of ownership in a company. Its price moves every trading day as buyers and sellers agree on what that piece is worth. Over long periods, prices tend to follow how the business does. Over days and months, they also follow how people *feel*, and that crowd behavior is what Elliott Wave theory tries to describe.

## Exchanges, tickers and trading days
- A stock trades on an **exchange** under a short code called a **ticker** or **symbol**, such as AAPL or KO.
- The US market is open on weekdays, minus holidays, for about 250 **trading sessions** a year.
- TideWatch reads **daily** prices: one summary of each session. A year of history is roughly 250 sessions.

## Investing and trading
- **Investing** usually means owning good businesses for years and letting them grow.
- **Trading** means holding for days to months to profit from price swings.
- Elliott Wave analysis is mostly used for **timing**: deciding when the odds of a move look better or worse. It works alongside a long-term plan. It is not a replacement for one.

## Long and short
- Going **long** means buying, hoping to sell higher later.
- Going **short** means borrowing shares to sell now, hoping to buy them back cheaper. Shorting can lose more than you put in, and most beginners should not do it.
- When TideWatch says **SELL**, read it as "the pattern points down from here". For someone who owns the stock, that might mean taking some profit. It never means you have to short.

## Orders you will meet at a broker
- **Market order:** buy or sell now at whatever the price is. Fast, but the price can surprise you on thinly traded stocks.
- **Limit order:** buy or sell only at your price or better. You may not get filled.
- **Stop order (stop-loss):** becomes a market order if price reaches a level you set. It is how you put a ceiling on a loss.
- **Bid, ask and spread:** buyers bid, sellers ask, and the gap between them is a hidden cost every time you trade. It is wide on penny stocks and thin stocks.

## Diversification
Do not put a large share of your money on any one idea. A pattern on one chart can fail for reasons no chart shows, such as an earnings surprise, news or a market-wide drop. Spreading money across many holdings, and keeping each trade small, keeps one mistake from hurting you badly.

# risk | Risk first: the part that keeps you in the game
Every experienced trader says the same thing: **managing risk matters more than picking winners.** A good method with no risk control still goes broke. An average method with careful risk control can survive long enough to improve.

## Why losses hurt more than gains help
| If you lose | you need to gain this to get back to even |
| 10% | 11.1% |
| 25% | 33.3% |
| 50% | 100% |
| 75% | 300% |
That is why the first goal is to avoid large losses, not to find the biggest winner.

## Decide where you are wrong before you enter
A **stop** is the price at which your idea is proven wrong. You decide it before you buy, and you honor it. Elliott Wave is unusually helpful here, because every count comes with prices where the count stops being valid. TideWatch prints them on every actionable card.

## The 1% habit and position size
Many traders risk at most **1% to 2% of their account** on any one trade. "Risk" means what you lose if the stop is hit, not the size of the position.

**Shares to buy = (account × risk %) ÷ (entry price − stop price)**

Example: a $10,000 account risking 1% is willing to lose $100. Entry $69.00, stop $67.50, so each share risks $1.50. $100 ÷ $1.50 = **66 shares**, about $4,554. That is 45% of the account in one stock, which is a lot, so many people also cap any position at, say, 20% of the account. With that cap you would buy 28 shares and risk only about $42. Both limits protect you.

## Risk / reward and expectancy
- **Risk / reward (R:R)** compares what you stand to gain (target minus entry) with what you stand to lose (entry minus stop). A setup with $9 of reward and $1.50 of risk is **6 : 1**.
- **Expectancy** puts win rate and R:R together. If you win 40% of the time, your average win is 2 times your risk, and your average loss is 1 times your risk: 0.4 × 2 − 0.6 × 1 = **+0.2** of your risk per trade, on average. You can be wrong more often than right and still come out ahead, if the winners are bigger than the losers.
- No pattern gives certainty. TideWatch's **track record** numbers show how often each kind of setup worked on past prices, so you can think in odds instead of hopes.

## Habits that protect beginners
- **Paper trade first.** Write down entry, stop and target, and follow the result for a few months before you use real money.
- **Keep a journal.** Record why you took a trade and what happened. Patterns in your own mistakes are worth more than patterns in charts.
- **Never invest money you will need soon**, and never borrow to trade.
- **Expect losing streaks.** Even a sound method can lose five or ten times in a row.

> A plan you write before the trade is worth more than any analysis you do during it. Decide the entry, the stop, the target and the size, then let the plan do the work.

# charts | Reading a price chart
## Candles
Each **candle** is one trading day:
- The **body** runs from the open to the close. It is drawn one way when the close is above the open (an up day) and the other way when it is below (a down day).
- The thin **wicks** reach to the day's **high** and **low**.
- **Volume**, the number of shares traded, is drawn in a lower panel. Big moves on big volume carry more conviction than big moves on little volume.

## Trends and swings
Price rarely moves in a straight line. It moves in **swings**: a run up, a pullback, another run. The turning points are **pivots**, swing highs and swing lows. An **uptrend** makes higher highs and higher lows, and a **downtrend** makes lower lows and lower highs. Elliott Wave theory is a way of naming those swings and guessing which one comes next.

## Moving averages
A **simple moving average (SMA)** is the average close of the last N days. The 20-day SMA follows short-term movement, and the 50-day SMA follows the medium term. Price above a rising average is a sign of strength, and below a falling one a sign of weakness. The Explore chart can draw both.

## Linear and log scale
On a **linear** scale, each dollar takes the same space. On a **log** scale, each *percent* takes the same space, so a move from $10 to $20 looks the same as $100 to $200. Log scale makes long histories and big moves easier to compare. Explore has a **Log** switch.

## RSI: how strong a move is
The **Relative Strength Index (RSI)** measures how strong recent up days have been compared with recent down days, on a scale of 0 to 100, usually over 14 days. TideWatch uses a 14-day RSI to compare the strength of wave 3 with the strength of wave 5. More on that under *RSI divergence*.

% Elliott Wave theory

# ewbig | The big idea
In the 1930s Ralph Nelson Elliott noticed that market prices, driven by crowds moving between optimism and pessimism, tend to unfold in repeating shapes. His core observation is simple:

> In the direction of the larger trend, price moves in **five waves**. Against it, price corrects in **three waves**. A full cycle is five up and three down: eight waves.

## Motive and corrective waves
- **Motive waves (1, 3, 5)** move with the trend. Waves 2 and 4 inside them are small pauses.
- **Corrective waves (A, B, C)** move against the trend and give back part of the advance.

## Patterns inside patterns
The pattern is **fractal**: each wave is made of smaller waves of the same shape. Wave 1 of a large advance contains its own five smaller waves, and wave 2 contains its own three. Elliott called these levels **degrees**. The same chart can be counted at a large degree (months) or a small one (days). Which degree you look at changes the answer, which is why TideWatch lets you choose it.

## Why it might work, and why it might not
The theory is about **crowd psychology**: hope, greed, doubt and fear repeat. That gives it some intuitive appeal. But the theory is also **flexible**. There is usually more than one legal way to count a chart, and it is easy to see a perfect five waves after the fact. Serious users treat a count as a **hypothesis with a price where it fails**, never as a forecast. TideWatch is built around that discipline.

# impulse | The five-wave impulse, wave by wave
An **impulse** is five waves in the trend's direction. Here is the usual personality of each wave, described for an uptrend (a downtrend is the mirror image):
- **Wave 1:** the first rally off a low. Most people still think the old downtrend is in charge, so it is often doubted.
- **Wave 2:** a pullback that gives back a large part of wave 1, often half or more. It cannot go below where wave 1 started.
- **Wave 3:** usually the longest and strongest wave. The crowd catches on, volume grows, and the move is hard to miss. It is never the shortest of waves 1, 3 and 5.
- **Wave 4:** a sideways or choppy pause. It usually gives back less than wave 2 did, and it does not drop into wave 1's price range.
- **Wave 5:** the last push. Price often makes a new high but with less force behind it. Momentum often fades (see *divergence*).

After a five-wave advance, the theory expects an **A-B-C correction** that gives back part of it.

## The two places TideWatch looks
TideWatch is built around the two moments in an impulse where the theory gives the clearest read:
- **Approaching wave 5:** waves 1 to 4 are in place and price has turned in the trend's direction off the end of wave 4. The theory says one more wave is likely, and the wave-4 low is a clean place to be wrong.
- **Wave 5 complete:** a full five waves just finished. The theory says a correction is likely next.

It also recognizes two earlier setups, the end of a wave 2 (with wave 3 ahead) and a finishing A-B-C correction, which you will see on cards as their own wave positions.

! That is what the **theory** says. In TideWatch's own test, approaching wave 5 showed **no measured edge**, long or short, so those cards are marked **Low**. See *Strength and fit* for the figures.

# rules | The three rules that cannot be broken
Elliott's theory has a few **hard rules**. If a count breaks one, it is not a valid impulse, however nice it looks.
1. **Wave 2 never moves beyond the start of wave 1.** In an uptrend, wave 2 cannot fall below wave 1's low.
2. **Wave 3 is never the shortest** of waves 1, 3 and 5.
3. **Wave 4 does not enter wave 1's territory.** In an uptrend, wave 4's low stays above wave 1's high.

## How TideWatch checks them
Every labeled count is tested, and the detail view lists each test with a ✓ or ✕ under **Elliott rule checks**:
| Stage | Checks shown |
| Wave 5 complete | Wave 2 holds above wave 1 origin · Wave 3 is not the shortest impulse · Wave 4 stays clear of wave 1 territory |
| Approaching wave 5 | Wave 2 holds above wave 1 origin · Wave 3 extended (≥ wave 1) · Wave 4 stays clear of wave 1 territory · Price turning into wave 5 |

While wave 5 has not happened yet, "wave 3 is not the shortest" cannot be checked, so TideWatch asks for a wave 3 at least about as long as wave 1 instead, and it also checks that price has actually started turning into wave 5.

> A rule is a law. If price later breaks one, the count is dead, and the right response is to drop it, not to re-label it until it fits again.

# guidelines | Guidelines: what usually happens
Beyond the rules, Elliott described **guidelines**: tendencies that hold often but not always. A count that misses a guideline is still legal. It is just less typical, so hold it more loosely. TideWatch shows guidelines with filled dots ● (met) and hollow dots ○ (missed), never with ✓ and ✕, to keep them visibly different from rules.
- **Alternation:** waves 2 and 4 tend to differ in character. If one is a deep, sharp drop, the other is often shallow and sideways. TideWatch counts this as met when their retracements differ by at least 20 percentage points.
- **Wave 3 is the longest** of the impulse waves in most impulses.
- **Wave 2 retraces about 50% to 61.8% of wave 1** (TideWatch accepts 45% to 70%).
- **Wave 4 retraces about 38.2% of wave 3** (TideWatch accepts 20% to 50%).
- **Waves 1 and 5 tend toward equal length when wave 3 extends** (within 25%). Shown only once wave 5 exists and wave 3 is at least 1.618 times wave 1.

## Two structural facts
The detail view can also show small tags:
- **wave N extended:** one impulse wave is at least 1.618 times as long as the next longest. Usually that is wave 3.
- **truncated fifth:** wave 5 failed to get past the end of wave 3. A truncation is a sign of weakness in the trend.
- **hinges on an unconfirmed pivot:** the call depends on the latest swing point, which could still change as new days arrive. See *Common mistakes*.

# corrections | Corrections: A-B-C
Corrections are harder to read than impulses, because they come in more shapes. TideWatch recognizes the common three-wave family and names the shape it sees from two ratios: how far B went compared with A, and how far C went compared with A.
| Shape | What it looks like | How TideWatch tells |
| Zigzag (5-3-5) | A sharp move against the trend: A down, a small bounce B, then C down again past A | B gives back no more than about 81% of A |
| Flat (3-3-5) | A sideways pause. B returns nearly to where A started, and C ends near A's end | B is 81% to 105% of A, and C is at least 90% of A |
| Running flat | Like a flat, but C falls short, a sign the main trend is pushing hard | B is 81% to 105% of A, and C is under 90% of A |
| Expanded flat | B overshoots the start of A, then C runs past the end of A | B is more than 105% of A |

On a card you will see a finishing correction as **Maturing A-B-C pullback** (a dip inside an uptrend, read as BUY) or **Maturing A-B-C bounce** (a rally inside a downtrend, read as SELL). The detail view adds the shape as a tag.

! Corrections are where Elliott counts go wrong most often. Many real corrections are longer and messier (triangles, double threes) than these simple shapes, and TideWatch does not try to label those.

# fib | Fibonacci ratios and where they come from
The Fibonacci sequence (1, 1, 2, 3, 5, 8, 13, 21, …) produces a few ratios that Elliott practitioners watch: **0.236, 0.382, 0.5, 0.618, 1.0, 1.618, 2.618**. Wave lengths often relate to each other in roughly these proportions. Nobody has proven why, and the fit is loose, but the ratios give you sensible places to look.

## Retracements: how far a pullback goes
A **retracement** measures a correction as a fraction of the wave before it. A wave 2 that gives back half of wave 1 has retraced 0.5.
| Relationship | Typical values |
| Wave 2 ÷ Wave 1 | 0.382, 0.5, 0.618 |
| Wave 3 ÷ Wave 1 | 1.618, 2.618 |
| Wave 4 ÷ Wave 3 | 0.236, 0.382 |
| Wave 5 ÷ Wave 1 | 0.618, 1.0, 1.618 |
This is the same table TideWatch shows under **Fibonacci relationships**, with your chart's observed ratios beside the typical ones. The closer they match, the higher the pattern's **fit**.

## Projections: where a wave might end
For an approaching wave 5, TideWatch's headline target measures from the end of wave 4 by **the larger of wave 1's length or 0.618 × wave 3's length**. If wave 3 came out shorter than wave 1, the target is capped at wave 3's length, because a longer wave 5 would make wave 3 the shortest and break a rule.

It also lists other common projections as prices:
- wave 5 = wave 1 (equality, the usual case when wave 3 was the extended wave),
- wave 5 = 0.618 × wave 3, and wave 5 = 1.0 × wave 3,
- wave 5 = 1.618 × wave 1 (a fifth-wave extension),
- 0.618 × the whole of waves 1 to 3, measured from wave 4.
When several of these land near each other, that price **cluster** is worth more attention than any single line.

## After a completed five
For a finished impulse, TideWatch lists how far the coming correction might retrace the whole move: 23.6%, 38.2% (a typical wave-A end), 50%, 61.8% (a typical wave-C end) and 78.6% (deep, the count is at risk), plus **wave-4 territory**, where corrections of one larger degree often end.

> Treat Fibonacci levels as zones, not exact prices. A level that lines up with an old swing point, the trend channel or a round number deserves more weight.

# degree | Wave degree, threshold and depth
Which swings count as waves depends on how big a move you insist on. TideWatch handles this with two settings in the **Wave tuning** section.

## Reversal threshold: the size of a swing
TideWatch finds turning points with a **zigzag**: a new swing starts only after price reverses by at least the threshold percentage. The default is **6%**, and the range is 2% to 12%.
- **Higher** means only large moves count, so you see bigger, slower waves and fewer results.
- **Lower** means small wiggles count, so you see smaller, quicker waves and more, noisier results.

The threshold is **scaled to each stock's own volatility** (between half and double your setting), so a calm utility and a jumpy growth stock are read at a comparable degree. The volatility is measured over the last six complete calendar months, so a stock's threshold changes about once a month, not every day.

## Recursion depth: patterns inside patterns
Because waves contain smaller waves, TideWatch can re-scan each labeled wave for its own five-wave structure, using a finer threshold each time. **Depth 0** shows the main waves only. Higher depths (up to 3) add nested **sub-waves**, drawn in violet on the detail chart. The default is 2.

> Start with the defaults. Change one setting at a time, and notice how the count changes. That teaches you more about degree than any definition.

# invalidation | Stops, invalidation and targets
This is where Elliott Wave earns its keep. Every count tells you where it is wrong. TideWatch keeps two different "wrong" prices apart on purpose:
- **Stop · thesis:** the price at which *this setup* has failed. For an approaching wave 5, it is the end of wave 4: if price goes back past it, the turn into wave 5 never happened.
- **Invalidation · by rule:** the price at which *the count itself* becomes illegal. For an approaching wave 5, it is the end of wave 1, because wave 4 may not enter wave 1's territory.

The stop comes first and is closer. The invalidation is further away and is the gravest news. Mixing them up is how people talk themselves out of honoring a stop.

## A worked example (made-up numbers)
A stock rallies from **$50 to $60** (wave 1), pulls back to **$55** (wave 2, a 0.5 retracement), rallies to **$72** (wave 3, 1.7 × wave 1), and dips to **$67.50** (wave 4, about 0.26 of wave 3). It has just turned up to **$69**.
| Level | Price | Why |
| Target | $78.01 | wave 4 plus the larger of wave 1 ($10) or 0.618 × wave 3 ($10.51) |
| Stop · thesis | $67.50 | the wave-4 low |
| Invalidation · by rule | $60.00 | the top of wave 1 |
| Risk / reward | 6.0 : 1 | reward $9.01 against risk $1.50, from $69 |
All the rule checks pass, and all four guidelines that apply before wave 5 are met. Wave 3 is more than 1.618 times wave 1, so the count also gets a **wave 3 extended** tag. A card for it would read **BUY · low**, "Waves 1–4 in place — wave 5 up likely ahead". The strength is **Low** however tidy the pattern is, because this kind of setup has not beaten the market in TideWatch's test.

## After a completed five
When five waves have just finished, the call is the **reversal**, so the levels flip:
- the **stop** is the wave-5 extreme (past it, wave 5 is still extending, not finished),
- the **target** is wave-4 territory, where corrections often end,
- there is no separate rule invalidation row.

## When the numbers are withheld
- If price has already moved past the stop or the target, there is **no live risk / reward**, and TideWatch says so instead of showing a misleading ratio.
- If a projection lands at or below zero (it can happen on a stock that has already fallen most of the way to nothing), TideWatch **withholds the target** and explains why. The stop and invalidation still hold.
- If waves 1 to 4 are in place but price has already reached the wave-5 target, the card says **target already reached** and reads HOLD, because the move it pointed at has happened.

# momentum | RSI divergence: wave 5 against wave 3
A real wave 3 is usually strong in every way. A wave 5 often makes a new price extreme with **less momentum** behind it. That mismatch is called **divergence**, and it is one of the classic signs that a move is late.

TideWatch measures a 14-day RSI at the end of wave 3 and at the end of wave 5 (or at today's price, while wave 5 is still under way), and tells you which of three readings applies:
- **Divergence:** price went past the wave-3 extreme, but RSI fell. That is the signature of a fifth wave, not a third.
- **RSI confirms:** price went past wave 3 and RSI went with it. No divergence yet, which argues the move is not finished.
- **Nothing to diverge from:** price has not exceeded the wave-3 extreme yet.

@web You will find this reading under **RSI, wave 5 against wave 3** in the detail view.
@win You will find this reading under **RSI, wave 5 against wave 3** in the detail window.

This is about the strength of one wave inside one chart. It is a different thing from the **momentum rank**, which compares a stock's past year with other stocks. That one has its own chapter, *Momentum: which stocks are leading*.

# mistakes | Common mistakes and honest limits
## Mistakes people make with Elliott Wave
- **Forcing a count.** If you have to squint, there is no count. "No high-confidence count" is a perfectly good answer, and TideWatch gives it often.
- **Moving the stop when the count fails.** Re-labeling waves so you can keep a losing trade is the single most common way Elliott traders lose money.
- **Ignoring the alternate count.** Most charts can be counted more than one way. TideWatch shows the runner-up count; when it scores close to the preferred one, hold the preferred one loosely.
- **Mixing degrees.** A five-wave move on a daily chart can be wave 1, 3 or C of something bigger. Your threshold and depth settings decide which degree you see.
- **Trading every signal.** Patterns are common. Good risk / reward and a measured track record are rarer. Filter hard.

## Limits of any automated count
- **Hindsight.** A pattern is clearest after it is over. The last swing point on a chart is never final until price moves far enough away from it.
- **Repainting.** Because the last pivot can still change, a call can change when new days arrive. TideWatch marks calls that depend on an unconfirmed pivot with **· unconfirmed** and a tag, and it tells you when a symbol's call or count has **changed** since your last scan.
- **Simple shapes only.** TideWatch labels impulses and simple A-B-C corrections. It does not label triangles, diagonals, or complex combined corrections.
- **No proven edge in the headline setup.** Approaching wave 5 did no better than the market in TideWatch's own test. Treat it as a way to read a chart, not as a reason to trade.
- **Past results.** The track record figures come from only 40 US stocks from 2021 to 2026, mostly a rising market. They were picked in 2026, so companies that failed or were delisted are missing, and that can flatter the results. They are a guide, not a promise.
- **Fit is not probability.** The fit score says how cleanly price matches the template. It does not say how likely the next move is.

! If TideWatch and your own judgement disagree, your judgement and your risk plan win. The tool's job is to point at charts worth a closer look.

% Using TideWatch

# tour | A tour of the screen
@web The screen has three parts:
@win The window has four parts:
@win - **The menu bar:** File, Scan, View and Help, with every keyboard shortcut beside its command.
- **The header:** the TideWatch name, a **Not investment advice** notice, and the **version** label, which opens the list of what changed in each version.
@web - **The rail** on the left (on top, on a phone): the mode tabs and the settings, grouped into sections that open and close. The big **Scan** button stays at the bottom of the rail, or at the bottom of the screen on a phone, so it is always in reach.
@win - **The rail** on the left: the mode tabs and the settings, with the big **Scan** button. Drag the divider to resize it, or fold it away with **Ctrl+B**.
- **The results** on the right: the match count and status line, the **Sort** menu, and the cards. In Explore mode this area shows one large chart instead.

## The three modes
- **Watchlist:** scan a list of tickers you type in.
- **{UNI}:** screen a whole list of stocks, such as the Dow 30.
- **{EXP}:** chart one stock in detail, with its wave count drawn on candles.

## Small help everywhere
@web Settings carry a one-line hint under them. Anything longer sits behind a small disclosure, such as "What this changes", that you can open when you need it.
@win Settings carry a one-line hint under them. Anything longer sits behind a small **? why** link beside the setting.
@web You can open this guide at any time with the **Guide** button in the header, or by pressing **?** on your keyboard.
@win You can open this guide at any time from **Help ▸ Investing 101 guide** or with **Shift+F1**.

# sources | Data sources and API keys
TideWatch needs daily prices. It does not sell or bundle data. You choose a **source**, and for real prices you paste your own free key from that provider.
| Source | Free tier | Good for |
| Demo | built in, offline, unlimited | learning and trying features; the prices are synthetic |
| Twelve Data | 800 requests a day, 8 a minute | screening a universe; the practical free choice |
| Massive | 5 a minute, no daily cap, 2 years of end-of-day prices | steady scans; it also builds the Penny stocks universe and the market list momentum is ranked against |
| Financial Modeling Prep | 250 a day | mid-size screens, about 5 years of history |
| Alpha Vantage | 25 a day, latest 100 sessions | a short watchlist only; prices are not split-adjusted |
| Finnhub | history needs a paid plan | paid keys; free keys get quotes only |
Limits were checked in November 2026. Providers change them, so check their own pages.

## Your key
- Pick the provider in **Data source**, then paste your key into **API key**. The key is sent only to that provider, and only when you ask for data.
@web - Tick **Remember** to keep the key in this browser for next time. It is lightly scrambled, not encrypted, so leave it unticked on a shared computer. **Show** reveals what you typed, and **Forget saved key** deletes a remembered one.
@win - Tick **Remember this key on this device** to keep it. Windows encrypts it for your user account. **Show** reveals what you typed, and **Forget saved key** deletes a remembered one.
- The line under the source shows TideWatch's own **count of requests spent today**, so a long scan does not silently run past a free daily limit. Click it to reset the count, for example after upgrading your plan. It only changes TideWatch's bookkeeping, not anything at the provider.

## Check that it works
{SRC} has the full table of providers and a **connectivity self-check**. It tests the engine, the charts, saved-key storage, and whether each provider answers with your key. Providers without a saved key show a warning, which is expected.

## Privacy in one paragraph
TideWatch sends nothing anywhere at startup and has no tracking. Requests go only to the source you picked, when you scan, load a chart, run the self-check or turn on live quotes. If you have saved a Massive key, a scan on any source also asks Massive, at most once a day, for the lists behind the market ranking and the Penny stocks and Momentum leaders universes; choose **This scan only** to leave the ranking list out. Your settings, keys and scan memory stay on your own computer.

> Demo mode is the best classroom. Its prices are made up, but the analysis is exactly the same code that reads real prices.

# watchlist | Watchlist mode
Use Watchlist when you already know which stocks you care about.
1. Choose the **Watchlist** tab.
2. Type tickers into **Tickers**, separated by commas or spaces, for example `AAPL, MSFT, KO`.
3. Check the **Data source**, and set filters if you want (see *Filters*).
4. Press **Scan watchlist**.

Cards appear as each ticker finishes. On a rate-limited source TideWatch waits between requests and shows a countdown, so it stays within the free limit. Press the button again (it reads **Stop** while running) to end a scan early.
@win You can also press **F5** or **Ctrl+R** to run, and **Esc** to stop.

The status line under **Matches** says how many were scanned, how many matched, how many your filters hid and why, how many errors there were, and how many symbols **changed** since your last scan.

# universe | {UNI} mode
Use this mode to screen a whole list and let TideWatch find the interesting charts.
## Universes
- **Dow 30** and **Large-cap sample** are built in.
- **Momentum leaders** is the top fifth of the US market by momentum: about 200 stocks out of the 1,000 most-traded. Momentum picks the stocks, and the wave count reads their charts. It needs a Massive key. See *Momentum: which stocks are leading*.
- **Penny stocks · under $5, liquid** is built from one Massive request that lists every US stock's latest day, keeping common stocks under $5 that trade enough to matter. It needs a Massive key, and it is cached for the day. The scan itself can then run on any source.
- **Custom list** lets you paste your own tickers (commas, spaces or new lines).

## Batches and resuming
- **{BATCH}** is set automatically to fit your source's per-minute limit.
- **Start at** lets you continue a large universe across several sessions. If a free daily limit stops a scan partway, note where it stopped and start there tomorrow.

The hint under the universe estimates how long a scan will take on your source.

! Penny stocks move fast, trade thinly and are easy to push around. Treat any pattern on them with extra caution and smaller size.

# ranking | Momentum: which stocks are leading
Momentum asks a simple question: how has this stock done over the past year, next to other stocks? It is a different method from Elliott Wave. Momentum looks **across many stocks** and says which ones have been leading. The wave count looks **inside one chart** and says where that stock may stand.

## How it is measured
- TideWatch takes the price change over the past year and **leaves out the latest month**, because a stock's latest month often partly reverses. That month is shown on a line of its own.
- In trading days, that is the change from 252 days ago to 21 days ago. It needs 253 days of prices. A newer stock shows "needs 253 days" and how many it has.
- It is a price change only. Dividends are not counted.
- The **rank** says how many of the other stocks it is ahead of. A rank of 95 means its year beat 95% of them.
- The five small blocks are **five fifths** of the list, and one is lit. They are plain white on purpose: this is not a buy or sell mark.

## What it is ranked against
@web The **Momentum** section of the rail has **Rank against**:
@win The rail has **Rank momentum against**:
- **The US market** means the 1,000 most-traded US common stocks at $5 or more, with funds left out. TideWatch builds that list from Massive's free plan: three requests a day, plus about six once a month to tell stocks from funds. It needs a saved Massive key, and it works whichever source you scan with. The first build of the month takes about two minutes.
- **This scan only** ranks the stocks in your scan against each other. It takes 20 or more to rank. TideWatch also falls back to this when there is no market list.
- Demo ranks its made-up stocks against a made-up market.
**Show momentum** hides or shows the top fifth, the middle, the bottom fifth and stocks with no rank. It works on the results already on screen, so nothing is scanned again.

## Why a card may show no rank
- **needs 253 days:** the stock has not traded that long, or the source sends less than a year.
- **prices not split-adjusted:** Alpha Vantage does not adjust its free prices for splits, so a year read from them could be wrong. With a Massive key, stocks on the market list get their momentum from there.
- **list too short:** fewer than 20 stocks to rank against.
- **past date:** you asked for an older date, and the market list is today's.

## Reading the two together
The detail view shows momentum first and the wave count second, with one line that sets them side by side. When a leading stock's count points down, or a lagging stock's count points up, TideWatch says plainly that **the two disagree**. It does not blend them into one score, and momentum never changes the count, the signal, the fit or the strength.

## What the test found
Momentum is one of the most studied patterns in stock prices, and its effect has shrunk since it became widely known. TideWatch's author tested this exact measure on 466 large US companies from 1991 to 2015. The top fifth did **0.22% better per 40-day trade** than the average stock, after costs. The likely range runs from −0.54% to +0.97%, so **it could be luck**. It did 0.84% better in the first half of those years and 0.21% worse in the second.
- Companies that failed or were bought out were missing from that data, which may make momentum look weaker than it was.
- Whether a leading stock with an upward count does better than either reading alone has not been tested, so TideWatch does not suggest that it does.

! A high rank says a stock **has** gone up more than others. It does not say it will keep going. Leaders can fall fast, and many tend to fall together.

# tuning | Wave tuning
Two sliders decide how TideWatch reads waves. The theory behind them is in *Wave degree, threshold and depth*.
- **Reversal threshold — wave degree** (2% to 12%, default 6%): how big a reversal must be to count as a new swing. Higher means bigger, fewer waves. Lower means smaller, more numerous waves.
- **Recursion depth** (0 to 3, default 2): how many levels of sub-waves to look for inside each wave.

These settings apply to scans and to Explore. TideWatch remembers your choices between visits.

> If a scan gives you too many noisy results, raise the threshold a little. If it gives you nothing on a calm list, lower it.

# filters | Filters
@web The **Filters** section decides which results come back. Everything here filters what you see; none of it changes the analysis itself.
@win The filter settings in the rail decide which results come back. Everything here filters what you see; none of it changes the analysis itself.
- **Pattern stage:** *Any stage*, *Approaching wave 5* (waves 1 to 4 done, wave 5 pending), or *Wave 5 complete*.
- **{DATED}:** keep only patterns whose wave 5 ended (complete) or whose wave 4 ended (approaching) inside a date range. Setting a date pulls deeper history, which costs more requests on some sources.
- **Show signals:** Buy, Sell and Hold. Hold is off by default because it usually means "nothing to do".
- **Show strength:** Strong, Moderate and Low. See *Strength and fit*.
- **Liquidity:** hide stocks that trade less than a dollar amount per day (median of the last 20 sessions). The default is $250k a day. A source that sends no volume is never hidden by this filter.
- **Momentum:** has its own setting, **Show momentum**. See *Momentum: which stocks are leading*.
- **Hide charts with a one-day jump:** hide charts that contain a one-day move the size of a stock split. See *Data checks*.
- **Reset matches:** clear the results on screen.

The status line tells you how many results each filter hid, so a quiet scan is never a mystery.

# cards | Reading a result card
Each match is a card. From top to bottom:
- **Symbol and flags.** Small badges can appear: **Changed** (the call or count moved since your last scan), **Jump**, **Thin** and **Penny** (see *Data checks*). Hover over a badge to see the details.
- **Price.** The last daily close, or a **live price** with a dot and its change, if live quotes are on.
- **Momentum.** Which fifth of the list the stock's past year puts it in, its rank out of 100, and the year's change. If there is no rank, it says why. See *Momentum: which stocks are leading*.
- **Signal · strength.** For example **BUY · strong**. The signal is the direction the count points. The strength is how this *kind* of setup has done in the past.
- **Wave position.** Where the count says price is, with the date wave 4 or wave 5 ended.
- **Sparkline.** A small line of the last 64 closes, so you can judge the shape before opening the card.
- **Risk line.** Stop, target and R:R, shown when the setup is live.
- **Live line.** With live quotes on: where the live price sits against the levels.
- **Track record.** How often this kind of setup moved the right way, beside how often the market did by itself.
- **Fit bar.** How cleanly the pattern matches the Elliott template, from 0 to 100.

## What each wave position means
| Wave position | Signal | What it says |
| Waves 1–4 in place — wave 5 up likely ahead | BUY | an approaching wave 5 in an uptrend |
| Waves 1–4 in place — wave 5 down likely ahead | SELL | an approaching wave 5 in a downtrend |
| Wave 5 … under way — target already reached | HOLD | the expected move has already happened |
| End of impulse wave 5 (up) | SELL | five waves up just finished; a correction is likely |
| End of impulse wave 5 (down) | BUY | five waves down just finished; a rebound is likely |
| Completing wave 2 — wave 3 ahead | BUY or SELL | a pullback held, and the strongest wave may be next |
| Maturing A-B-C pullback / bounce | BUY / SELL | a correction looks finished inside the larger trend |
| Past 5-wave advance / decline (stale) | HOLD | an old pattern; new swings have formed since |
| No high-confidence count | HOLD | nothing clean at this degree |
A position ending in **· unconfirmed** depends on a swing point that could still change.

@web Click a card, or tab to it and press Enter, to open its full analysis.
@win Click a card to open its full analysis in a detail window.

# strength | Strength and fit: two different questions
TideWatch shows two numbers that beginners often mix up.

## Fit: how clean is the pattern?
The **fit** score (the bar at the bottom of a card) measures how closely the swings match Elliott's ideal proportions. It is a **shape score, not a probability**. A beautiful pattern can still fail.

## Strength: has this kind of setup actually worked?
**Strong**, **Moderate** and **Low** are **measured, not assumed**. Varangian Forge, TideWatch's author, tested every kind of setup it produces on real daily prices: 40 US stocks from 2021 to 2026, walking forward in time without peeking ahead. For each kind (for example, "approaching-wave-5 longs") the test asked how often price moved **one swing the right way before one swing the wrong way**, and compared that with how often the market did the same thing by itself.
- **Strong:** at least 200 examples, better than the market even at the low end of its 95% range, and better in both halves of the test, 2021 to 2023 and 2024 to 2026.
- **Moderate:** better than the market overall, but not by enough or not in both periods.
- **Low:** no better than the market, fewer than 100 examples, or a HOLD.

## What the test found
| Kind of setup | Right way first | The market by itself | Examples | Strength |
| Approaching wave 5, long | 51.7% | 54.3% | 294 | Low |
| Approaching wave 5, short | 44.3% | 45.7% | 115 | Low |
| A-B-C pullback, long | 59.5% | 54.3% | 647 | Strong |
| Wave 2 into 3, short | 52.4% | 45.7% | 525 | Strong |
| After five waves down, long | 58.4% | 54.3% | 329 | Moderate |
| After five waves up, short | 52.9% | 45.7% | 263 | Moderate |
| A-B-C bounce, short | 43.3% | 45.7% | 906 | Low |
| Wave 2 into 3, long | 52.7% | 54.3% | 619 | Low |

! **Approaching wave 5, TideWatch's headline setup, has no measured edge.** It moved the right way slightly less often than the market did by itself, both long and short.

Read the better rows with care too:
- **Strong means a few percentage points**, not a sure thing. A-B-C pullback longs still went the wrong way first about four times in ten.
- **The two Moderate rows lost to the market from 2021 to 2023** and beat it only from 2024 on.
- **All of it comes from 40 stocks that survived to 2026**, in a mostly rising market. Stocks that collapsed or were delisted were never tested, and many examples overlap in time, so the real uncertainty is larger than the 95% range suggests.
- **Trading costs are not included.** Spreads and fees come out of an edge this small.

Until these results hold up on stocks the test has never seen, treat every signal as something to study or paper trade, not a reason to put money in.

The detail view's **Track record** section gives the exact rate, its 95% range, the number of examples and the market's own rate for the setup you are looking at.

> When you sort or filter, ask "has this worked?" (strength) before "does this look nice?" (fit).

# detail | The detail view, section by section
@web Opening a card slides in a panel from the right. Press **Esc** or click outside it to close.
@win Opening a card opens a detail window. Press **Esc** to close it.

## The header and momentum
The symbol, price and company name (for well-known tickers) come first. Then **Momentum**: the rank, the fifth, and a chart of the year it is measured on, with the latest month dashed and marked as left out. One line under it sets momentum beside the wave count and says so when they disagree.

## The wave count
The badge gives signal, strength and fit. Short lines under it can note a **data-check jump**, a **change since your last scan**, the **live price**, the date wave 4 or 5 ended with the projected target, and the analyzed date range.

## The chart and its tools
- **Fit pattern** frames the labeled waves. **Zoom in**, **Zoom out** and **Full view** do what they say.
@web - Scroll or pinch to zoom, and drag to pan. Hover or tap for the values under the pointer.
@win - Use the mouse wheel to zoom and drag to pan. Hover for the values under the pointer.
- Layer switches under the chart: **wave labels** (1–5 or 1–4), **sub-waves & wave-5 projection** (violet), **fib retracement**, and **trend channel (2–4)**, which is off by default.

## The sections
- **Hypothesis:** the wave position and a plain-words rationale, plus tags such as *wave 3 extended*, *truncated fifth*, the correction's shape, or *hinges on an unconfirmed pivot*.
- **Track record:** the measured odds for this kind of setup (see *Strength and fit*).
- **Data check:** the last bar's date and source, whether the source adjusts for splits, liquidity, penny status and any jumps.
- **Invalidation & targets:** the target, the thesis stop, the rule invalidation, the **{CHAN}** where wave 5 meets the 2–4 trend channel, and the risk / reward from today's price.
- **RSI, wave 5 against wave 3:** see *RSI divergence*.
- **Elliott rule checks:** each hard rule with ✓ or ✕.
- **Guidelines:** the tendencies, with ● or ○ and the observed ratio.
- **Fibonacci relationships:** observed wave ratios beside the typical ones, and the projected wave-5 target.
- {LEVELS}: the projections or retracements as actual prices.
@web - **Wave timing:** how many sessions each wave took, compared with wave 1. A wave 3 that covered more ground in less time than wave 1 has the shape of a real third wave.
- **{ALT}:** the runner-up count, whether it obeys the rules, and how close it came. If it scored close to the preferred count, treat the preferred one as a preference, not a finding.

## The trend channel
Elliott's oldest target method draws a line through the ends of waves 2 and 4, and a parallel line through the end of wave 3. Wave 5 often ends near the upper line. TideWatch draws the channel when you switch it on and lists where wave 5 would meet it, a target that is independent of the Fibonacci ones.

# explore | {EXP} mode
Explore charts one stock in depth.
1. Choose the **{EXP}** tab and type a **Ticker**.
2. Optionally set **From** and **To** dates. Blank means the most recent year or so.
@web 3. Press **Load chart**.
@win 3. Press **Load chart** (or F5).

## What you get
- **Candles** with volume underneath. Hover or tap a candle for its date, open, high, low, close and volume.
- The **wave count** in white, read by the same engine and settings as a scan, on exactly this window of dates.
- The **momentum line**, the same as on a card. Explore ranks against the market list a scan has built; it does not build one itself.
- A **call line** with the signal badge, the wave position and any data-check badges, and a **Full analysis** button that opens the full detail view for this window.
- **Stat tiles:** last close, day change, period change, period high and low, average and last volume, and the number of sessions.

## Chart tools
- **Fit** frames the wave count together with today. **Zoom in**, **Zoom out** and **Full** change the view.
- **Waves** shows or hides the count. **SMA 20** and **SMA 50** draw moving averages. **Log** switches to a log price scale.
@web - Scroll or pinch to zoom and drag to pan.
@win - Use the mouse wheel to zoom and drag to pan.

! Explore reads the window you chose, while a scan card reads about the last 240 sessions. The two can count the same stock differently. That is not a bug: it is the degree question again.
[[try:explore|Open a demo chart in Explore]]

# datacheck | Data checks: Jump, Thin and Penny
TideWatch checks the price data itself and tells you when something about it deserves care. These checks never change the wave count; they only warn and filter.
- **Jump:** a one-day close-to-close move of **+40% or more, or −29% or more**. That is the size of a stock split. If the source does not adjust for splits (Alpha Vantage's free prices do not), a split looks like a crash and the count is built on a fake move. If the source does adjust, it is probably a real event, and a count built across a gap like that is fragile. The badge's tooltip names the split it resembles, such as a 2-for-1.
- **Thin:** the stock trades less than **$250k a day** (median of the last 20 sessions), or traded no shares at all on one of those days. Expect wide spreads and prices that move when you trade.
- **Penny:** under **$5** a share. Not a warning by itself, but a reason for extra care.

The **Liquidity** and **Hide charts with a one-day jump** filters use the same checks.

# changed | What changed since your last scan
TideWatch remembers the last result for each symbol, separately for each source and each wave setting. On your next scan, a **Changed** badge appears when:
- the **call changed**, for example from "Waves 1–4 in place · BUY" to "End of impulse wave 5 (up) · SELL", or
- the **count was redrawn**: same call, but its swing points moved.
The tooltip and the detail view say exactly what changed and since when. The status line counts how many symbols changed. This is the quickest way to follow a watchlist day to day.

# livequotes | Live quotes
Turn on **Live quote on each card** under Data source. After each scan, TideWatch fetches the current price for every match, at your source's pace, and reads it against the count's own levels:
| Live price is | What it means |
| between the stop and the target | the setup is still in play |
| at or past the target | the projected move has happened |
| past the stop | the setup failed |
| past the invalidation level | by the rules, this count is broken |
Each quote costs one request. Massive's free plan has no quotes, and in Demo mode the quotes are synthetic. Live prices never change the analysis, which is always read from daily closes.

# sortexport | Sorting and CSV export
## Sort
The **Sort** menu above the cards orders them by:
- **Signal, then pattern fit** (the default),
- **Pattern fit**, high to low,
- **Track record vs market**, best first,
- **Risk / reward**, best first,
- **Momentum rank**, high to low,
- **Symbol A–Z**.

## Export
{EXPORT} saves the matches on screen, in the order shown, as a CSV file that opens in Excel or any spreadsheet. It has 30 columns, including signal, strength, fit, stage, wave dates, target, stop, invalidation, risk / reward, liquidity, data-check flags, what changed, the live price, and the momentum return, rank, fifth and what it was ranked against. A scan is otherwise replaced by the next one, so export the ones you want to track or journal.

# selfcheck | Self-check, privacy and your data
## Self-check
{SRC} has **Run connectivity self-check**. It runs TideWatch's own tests of the engine, the data checks, momentum, the charts, storage, fonts and Demo mode, then tries each provider with your saved key. Use it when something seems off, such as a scan that stops after a few errors.

## Where your data lives
@web Everything TideWatch remembers (settings, remembered keys, scan memory, the market list and the request count) stays in this browser's local storage, under names starting with `tidewatch:`. Clearing the site's data removes it.
@win Everything TideWatch remembers (settings, encrypted keys, scan memory, the market list, the request count and an error log) stays in the `%APPDATA%\Tidewatch` folder. Deleting that folder removes it.
There is no account, no telemetry and no update check.

# keys | Keyboard and layout
@web ## Keyboard
@web - **?** opens this guide. **Esc** closes the guide, the detail panel or the version history.
@web - Cards are buttons: **Tab** to one and press **Enter** or **Space** to open it.
@web ## On a phone
@web The rail stacks above the results, and the Scan button sits in a bar along the bottom of the screen. Charts can be pinched to zoom and dragged to pan. This guide shows a chapter menu at the top instead of the side list.
@win ## Keyboard shortcuts
@win {KEYS}
@win ## Layout
@win - Drag the divider between the rail and the results to resize the rail. TideWatch remembers the width.
@win - **Ctrl+B** folds the rail away and brings it back. **View ▸ Reset the layout** restores the starting width.
@win - **Help ▸ Keyboard shortcuts** (F1) lists every key, read from the same table the menus use.

% Putting it together

# session | A worked session, start to finish
Here is one sensible way to use TideWatch, practiced in Demo mode first.
1. **Pick the question.** "Which of my watchlist stocks are near the end of wave 4?" Set **Pattern stage** to *Approaching wave 5*. It is the clearest pattern to learn on, but it has shown no edge over the market, so this is practice and not a trade idea.
2. **Keep the defaults.** Threshold 6%, depth 2. Leave the liquidity filter on.
3. **Scan.** Read the status line: how many matched, and what the filters hid.
4. **Sort by Track record vs market** so the kinds of setup with the best measured history come first. Approaching-wave-5 cards will all read **Low**.
5. **Triage by eye.** Skip cards with a **Jump** or **Thin** badge unless you understand why. Look at the sparkline and the risk line.
6. **Open the best one.** Read the hypothesis. Check that every **rule** passes. Count the guidelines met. Look at the **alternate count**: is it close?
7. **Check the levels.** Is the stop close enough that a sensible position size is possible? Is the risk / reward at least 2 : 1? Do several Fibonacci projections cluster?
8. **Check RSI and momentum.** For a complete five, RSI divergence supports the call. For an approaching wave 5, RSI that still confirms supports it. Then read the momentum rank: has this stock been leading or lagging, and does that agree with the count?
9. **Look wider.** Open the stock in **Explore** with a longer date range. Does the count still make sense at a larger degree? What is the 50-day average doing?
10. **Write the plan.** Entry, stop, target, position size from the 1% formula, and what would make you exit early.
11. **Track it.** Export the CSV. Scan again tomorrow and watch for the **Changed** badge.
[[try:demo|Try steps 1 to 6 with a demo scan]]

> Most days the right answer is "nothing here is good enough". That is the tool working, not failing.

# practice | A practice plan
## Your first month
- **Week 1:** Demo mode only. Run scans, open cards, switch every chart layer on and off, and read each detail section until you can explain it in your own words.
- **Week 2:** change the threshold and depth one at a time and watch how counts change. Try Explore on the same stock with different date ranges.
- **Week 3:** get a free key (Twelve Data is the practical choice) and scan a watchlist of stocks you know. Compare the counts with what you know happened.
- **Week 4:** start a **paper-trading journal**: for each setup you would take, write entry, stop, target and size, then follow it without real money.

## Before any real trade, ask
- Do all three rules pass, and does the count still hold on a longer Explore window?
- Is the strength Moderate or Strong? How many examples is that based on, and am I remembering that they come from 40 stocks that all survived?
- Are there data-check warnings?
- Is the alternate count close?
- Is the risk / reward at least 2 : 1 from today's price?
- Does the position size keep the loss to 1% or 2% of the account?
- Is there an earnings report or other news coming that could make the chart irrelevant?
- Have I written the exit plan down?

! If you are ever unsure, the safest trade is no trade. Talk to a licensed financial professional before risking money you cannot afford to lose.

# glossary | Glossary
| Term | Meaning |
| A-B-C | the three waves of a simple correction |
| Alternation | the guideline that waves 2 and 4 tend to differ in character |
| Approaching wave 5 | waves 1 to 4 complete, with price turning into wave 5 |
| Candle | one day's open, high, low and close drawn as a body and wicks |
| Correction | a move against the larger trend, usually in three waves |
| Degree | the size level of a wave; waves contain smaller waves of lower degree |
| Divergence | price makes a new extreme while RSI does not |
| Expectancy | average result per trade, combining win rate and size of wins and losses |
| Extension | a wave much longer than the others, usually wave 3 |
| Fibonacci ratio | 0.236, 0.382, 0.5, 0.618, 1.0, 1.618, 2.618 and so on |
| Fit | TideWatch's score for how cleanly price matches the template; not a probability |
| Flat | a sideways correction where B returns near the start of A |
| Guideline | a common tendency; breaking one is allowed |
| Impulse | a five-wave move in the direction of the trend |
| Invalidation | the price at which a count breaks a hard rule |
| Liquidity | how much money trades in a stock each day |
| Momentum rank | how a stock's past year, without its latest month, compares with other stocks, from 0 to 99 |
| Pivot | a swing high or swing low |
| Projection | an estimate of where a wave might end, from other waves' lengths |
| Recursion depth | how many levels of sub-waves TideWatch looks for |
| Retracement | how much of a wave a correction gives back |
| Reversal threshold | the smallest swing TideWatch counts as a new wave |
| Risk / reward | potential gain divided by potential loss |
| RSI | Relative Strength Index, a 0 to 100 gauge of how strong recent up days were |
| Rule | one of Elliott's three laws; breaking one kills the count |
| SMA | simple moving average |
| Stop | the price at which you exit because the idea failed |
| Strength | TideWatch's measured track record of a setup type: Strong, Moderate or Low |
| Track record | how often a setup type moved the right way first, beside the market's own rate |
| Truncation | a fifth wave that fails to pass the end of wave 3 |
| Unconfirmed | a call that depends on a swing point that may still change |
| Zigzag | a sharp three-wave correction (5-3-5) |

This guide is education, not financial advice. TideWatch outputs pattern-fit hypotheses, not predictions.
