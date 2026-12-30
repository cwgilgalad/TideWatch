# Third-party notices

TideWatch is by Varangian Forge and is MIT-licensed (see [LICENSE](LICENSE)). It also contains, or ships with, the work of
others under their own licences, listed here.

## Fonts embedded in `tidewatch-elliott-scanner.html`

The HTML app embeds two typefaces as WOFF2 data URIs, so it needs no network for fonts.

- **Space Grotesk.** Copyright 2020 The Space Grotesk Project Authors
  (https://github.com/floriankarsten/space-grotesk).
- **IBM Plex Mono.** Copyright © 2017 IBM Corp. with Reserved Font Name "Plex".

Both are licensed under the SIL Open Font License, Version 1.1, reproduced in full below. That
licence covers the fonts only, not TideWatch's own code.

## The .NET runtime, bundled in `Tidewatch.exe`

The Windows app is published self-contained, so the exe carries the .NET runtime and the Windows
Desktop (WinForms) runtime.

- Licensed under the MIT License. Copyright (c) .NET Foundation and Contributors.
- Their own third-party notices:
  - https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT
  - https://github.com/dotnet/winforms/blob/main/THIRD-PARTY-NOTICES.TXT

## Market data

TideWatch ships no market data. Demo mode generates its prices locally. Live sources (Twelve Data,
Massive, Financial Modeling Prep, Alpha Vantage, Finnhub) are reached with **your** API key, under
**your** agreement with that provider; their terms govern what you fetch.

Two exceptions are kept for testing, and neither is used by the apps:

- **`TW/smoke/tape_fixtures.json`** holds a few quote replies from Twelve Data's and Alpha Vantage's
  public demo keys. They pin the reply shapes the parsers must read.
- **The pinned real-price tape** (`TW/smoke/.yahoo_cache/`) is **not in this repository**. Its
  source's terms do not allow redistribution. The checks that need it skip when it is absent.

---

## SIL Open Font License, Version 1.1

-----------------------------------------------------------
SIL OPEN FONT LICENSE Version 1.1 - 26 February 2007
-----------------------------------------------------------

PREAMBLE
The goals of the Open Font License (OFL) are to stimulate worldwide
development of collaborative font projects, to support the font creation
efforts of academic and linguistic communities, and to provide a free and
open framework in which fonts may be shared and improved in partnership
with others.

The OFL allows the licensed fonts to be used, studied, modified and
redistributed freely as long as they are not sold by themselves. The
fonts, including any derivative works, can be bundled, embedded, 
redistributed and/or sold with any software provided that any reserved
names are not used by derivative works. The fonts and derivatives,
however, cannot be released under any other type of license. The
requirement for fonts to remain under this license does not apply
to any document created using the fonts or their derivatives.

DEFINITIONS
"Font Software" refers to the set of files released by the Copyright
Holder(s) under this license and clearly marked as such. This may
include source files, build scripts and documentation.

"Reserved Font Name" refers to any names specified as such after the
copyright statement(s).

"Original Version" refers to the collection of Font Software components as
distributed by the Copyright Holder(s).

"Modified Version" refers to any derivative made by adding to, deleting,
or substituting -- in part or in whole -- any of the components of the
Original Version, by changing formats or by porting the Font Software to a
new environment.

"Author" refers to any designer, engineer, programmer, technical
writer or other person who contributed to the Font Software.

PERMISSION & CONDITIONS
Permission is hereby granted, free of charge, to any person obtaining
a copy of the Font Software, to use, study, copy, merge, embed, modify,
redistribute, and sell modified and unmodified copies of the Font
Software, subject to the following conditions:

1) Neither the Font Software nor any of its individual components,
in Original or Modified Versions, may be sold by itself.

2) Original or Modified Versions of the Font Software may be bundled,
redistributed and/or sold with any software, provided that each copy
contains the above copyright notice and this license. These can be
included either as stand-alone text files, human-readable headers or
in the appropriate machine-readable metadata fields within text or
binary files as long as those fields can be easily viewed by the user.

3) No Modified Version of the Font Software may use the Reserved Font
Name(s) unless explicit written permission is granted by the corresponding
Copyright Holder. This restriction only applies to the primary font name as
presented to the users.

4) The name(s) of the Copyright Holder(s) or the Author(s) of the Font
Software shall not be used to promote, endorse or advertise any
Modified Version, except to acknowledge the contribution(s) of the
Copyright Holder(s) and the Author(s) or with their explicit written
permission.

5) The Font Software, modified or unmodified, in part or in whole,
must be distributed entirely under this license, and must not be
distributed under any other license. The requirement for fonts to
remain under this license does not apply to any document created
using the Font Software.

TERMINATION
This license becomes null and void if any of the above conditions are
not met.

DISCLAIMER
THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL THE
COPYRIGHT HOLDER BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.
