<!-- 261208_code -->
<!-- 261208_documentation -->

# 003 · Refining the Dudeburg narrator

- **Date** 2026-12-08
- **Status** Done
- **Area** Audio

## The goal

Make the intro voice easier to listen to and reduce the static heard during speech.

## What we did

The narrator now uses shorter gaps between words, steadier pitch and clearer stress. We removed the added breath noise from its voice profile and turned down the separate noise used to form consonants. A small amount remains for sounds such as S and SH. Other voices keep the original consonant gain by default.

## Verification

The solution built with zero warnings and errors. An isolated S measured 11 dB quieter with the new consonant gain, and an isolated vowel produced identical samples with and without that gain. Both chapters rendered successfully at about 59 seconds each. The narrator still needs an in-game listening check.
