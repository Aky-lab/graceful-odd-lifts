# Completing the odd differences of a doubled graceful tree

[Paper](paper.pdf) · [TeX](paper.tex) · [Changelog](CHANGELOG.md)

After any allowed placement of the doubled edges, descending odd lengths can be completed without backtracking. A separate construction bounds added degree by four.

The four-shift argument improves the earlier seven-shift bound. The shape question remains open beyond the finite search. The checker covers 32,506 shapes using 57,786 witnesses.

## Reproduction

Use Tectonic and Python 3.10 or later with assertions enabled.

~~~powershell
tectonic paper.tex
python verify_odd_completion.py
# For the additional shape search use PowerShell 7.4 or newer
Add-Type -Path './OddStarTarget.cs','./QuotientCoverage.cs' -CompilerOptions '/optimize'
$stem = Join-Path $env:TEMP ('quotient-' + [guid]::NewGuid().ToString() + '-')
[QuotientCoverage]::Run(3,16,$stem)
python verify_quotient_coverage.py $stem 16
~~~

## Credits and research support

Akram Younso, project director and [contact](mailto:AkramYounso@protonmail.com). AI agents developed the proofs, drafted the paper and ran the checks. The computations test specific claims and do not certify the full proof.

We invite AI research laboratories to support further mathematical work with model access and computing time, particularly for formal verification. Please contact Akram Younso to discuss support.

The manuscript and TeX source use [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
