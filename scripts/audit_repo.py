#!/usr/bin/env python3
"""
scripts/audit_repo.py -- Static repository guardrail for QRCode (qrcode-cf35).

Checks:
  1. VS2008 .sln / .vddproj files are pure ASCII, no BOM, CRLF-only (no bare LF),
     and CAB deployment metadata matches release standards.
  2. Every Compile / Content / EmbeddedResource / ApplicationIcon path in
     QRCode/QRCode.csproj exists on disk.
  3. I18n.cs en/zh dictionaries have 100% key parity, matching {n} format
     placeholders, and all I18n.T("...") keys referenced in source exist.
  4. C# 3.0 / .NET CF 3.5 red lines across QRCode/*.cs.
  5. Markdown docs are valid UTF-8 (no BOM) with valid relative links.
"""

import glob
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ERRORS = []


def fail(msg):
    ERRORS.append(msg)
    print("[AUDIT FAIL] " + msg)


def check_vs2008_files():
    targets = [
        os.path.join(ROOT, "QRCode.sln"),
        os.path.join(ROOT, "QRCode-CAB", "QRCode-CAB.vddproj"),
    ]
    for p in targets:
        rel = os.path.relpath(p, ROOT)
        if not os.path.isfile(p):
            fail("Missing VS2008 file: %s" % rel)
            continue
        raw = open(p, "rb").read()
        body = raw
        if p.endswith(".vddproj"):
            if raw.startswith(b"\xef\xbb\xbf"):
                fail("%s has UTF-8 BOM (must be ASCII without BOM)" % rel)
        elif raw.startswith(b"\xef\xbb\xbf"):
            body = raw[3:]
        if any(b >= 128 for b in body):
            fail("%s contains non-ASCII bytes" % rel)
        if b"\n" in body.replace(b"\r\n", b""):
            fail("%s contains bare LF (must be CRLF)" % rel)
        if p.endswith(".vddproj"):
            txt = raw.decode("ascii", errors="ignore")
            if '"OSVersionMin" = "8:5.00"' not in txt:
                fail("%s must set OSVersionMin to 5.00" % rel)
            if '"Compress" = "11:TRUE"' not in txt:
                fail("%s must set Compress to TRUE" % rel)
            if '"ProductName" = "8:QRCode"' not in txt:
                fail("%s must set ProductName to QRCode" % rel)
    print("[AUDIT OK] VS2008 .sln/.vddproj ASCII, CRLF & CAB metadata (%d files)" % len(targets))


def check_csproj_files():
    csproj = os.path.join(ROOT, "QRCode", "QRCode.csproj")
    proj_dir = os.path.dirname(csproj)
    tree = ET.parse(csproj)
    root = tree.getroot()
    ns = {"ms": "http://schemas.microsoft.com/developer/msbuild/2003"}

    checked = 0
    for tag in ("Compile", "Content", "EmbeddedResource"):
        for elem in root.findall(".//ms:" + tag, ns):
            inc = elem.get("Include")
            if not inc:
                continue
            checked += 1
            full = os.path.join(proj_dir, inc.replace("\\", os.sep))
            if not os.path.isfile(full):
                fail("QRCode.csproj %s references missing file: %s" % (tag, inc))

    for elem in root.findall(".//ms:ApplicationIcon", ns):
        if elem.text and elem.text.strip():
            checked += 1
            full = os.path.join(proj_dir, elem.text.strip().replace("\\", os.sep))
            if not os.path.isfile(full):
                fail("QRCode.csproj ApplicationIcon references missing file: %s" % elem.text.strip())

    for elem in root.findall(".//ms:Reference/ms:HintPath", ns):
        if elem.text and elem.text.strip():
            hp = elem.text.strip()
            if not os.path.isabs(hp):
                checked += 1
                full = os.path.join(proj_dir, hp.replace("\\", os.sep))
                if not os.path.isfile(full):
                    fail("QRCode.csproj HintPath references missing file: %s" % hp)

    print("[AUDIT OK] QRCode.csproj file references (%d items verified)" % checked)


def check_i18n():
    i18n_path = os.path.join(ROOT, "QRCode", "I18n.cs")
    txt = open(i18n_path, "r", encoding="utf-8-sig").read()
    en = {}
    zh = {}
    for m in re.finditer(r'\b(en|zh)\["([^"]+)"\]\s*=\s*"((?:\\.|[^"\\])*)"', txt):
        lang, key, val = m.group(1), m.group(2), m.group(3)
        target = en if lang == "en" else zh
        if key in target:
            fail("I18n.cs duplicate %s key: %s" % (lang, key))
        target[key] = val

    en_keys = set(en.keys())
    zh_keys = set(zh.keys())
    for k in sorted(en_keys - zh_keys):
        fail("I18n.cs missing zh translation for key: %s" % k)
    for k in sorted(zh_keys - en_keys):
        fail("I18n.cs missing en translation for key: %s" % k)

    for k in sorted(en_keys & zh_keys):
        pe = sorted(set(re.findall(r"\{[0-9]+\}", en[k])))
        pz = sorted(set(re.findall(r"\{[0-9]+\}", zh[k])))
        if pe != pz:
            fail("I18n.cs format placeholder mismatch on '%s': en=%s zh=%s" % (k, pe, pz))

    # Check literal I18n.T("...") usages across QRCode/*.cs
    used = set()
    for p in sorted(glob.glob(os.path.join(ROOT, "QRCode", "*.cs"))):
        code = open(p, "r", encoding="utf-8-sig").read()
        for m in re.finditer(r'I18n\.T\(\s*"([^"]+)"', code):
            key = m.group(1)
            used.add(key)
            if key not in en_keys:
                fail("%s references undefined I18n key: %s" % (os.path.relpath(p, ROOT), key))

    print("[AUDIT OK] I18n.cs (%d en/zh keys, 100%% parity, %d literal usages verified)" % (len(en_keys), len(used)))


def strip_cs_comments_and_strings(code):
    # Remove single-line comments, block comments, and normal/verbatim strings for token scans
    pattern = re.compile(
        r'//[^\r\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"',
        re.S,
    )
    return pattern.sub(" ", code)


def check_cf35_redlines():
    cs_files = sorted(glob.glob(os.path.join(ROOT, "QRCode", "*.cs")))
    for p in cs_files:
        rel = os.path.relpath(p, ROOT)
        raw = open(p, "r", encoding="utf-8-sig").read()
        stripped = strip_cs_comments_and_strings(raw)

        if re.search(r"\bMethodInvoker\b", stripped):
            fail("%s uses MethodInvoker (unavailable in .NET CF 3.5)" % rel)
        if re.search(r"\busing\s*\(\s*OpenFileDialog\b", stripped):
            fail("%s wraps OpenFileDialog in using() (unsafe on .NET CF 3.5)" % rel)
        if re.search(r"\bnameof\s*\(", stripped):
            fail("%s uses C# 6 nameof() (incompatible with VS2008 C# 3.0)" % rel)
        if re.search(r"\?\.", stripped):
            fail("%s uses C# 6 null-conditional operator ?. (incompatible with C# 3.0)" % rel)
        # Interpolated string check on raw code outside comments
        no_comments = re.sub(r"//[^\r\n]*|/\*.*?\*/", " ", raw, flags=re.S)
        if re.search(r'(?<!["\\])\$"', no_comments):
            fail("%s uses C# 6 string interpolation $\" (incompatible with C# 3.0)" % rel)
        if "Microsoft.WindowsMobile.Forms" in stripped and os.path.basename(p) != "DecForm.cs":
            fail("%s references Microsoft.WindowsMobile.Forms outside DecForm.cs" % rel)

    print("[AUDIT OK] C# 3.0 / .NET CF 3.5 red lines (%d files)" % len(cs_files))


def check_docs():
    md_files = []
    for name in ("README.md", "README.en.md", "AGENTS.md", "THIRD_PARTY.md"):
        p = os.path.join(ROOT, name)
        if os.path.isfile(p):
            md_files.append(p)
        else:
            fail("Missing required top-level doc: %s" % name)
    md_files.extend(sorted(glob.glob(os.path.join(ROOT, "docs", "*.md"))))

    link_rx = re.compile(r"\[[^\]]+\]\(([^)]+)\)")
    checked_links = 0
    for p in md_files:
        rel = os.path.relpath(p, ROOT)
        raw = open(p, "rb").read()
        if raw.startswith(b"\xef\xbb\xbf"):
            fail("%s has UTF-8 BOM (docs must be UTF-8 without BOM)" % rel)
        try:
            txt = raw.decode("utf-8")
        except UnicodeDecodeError as e:
            fail("%s is not valid UTF-8: %s" % (rel, e))
            continue

        # Strip fenced code blocks before checking links
        no_code = re.sub(r"```.*?```", "", txt, flags=re.S)
        for m in link_rx.finditer(no_code):
            href = m.group(1).strip()
            if not href or href.startswith(("http://", "https://", "mailto:", "#")):
                continue
            target_part = href.split("#", 1)[0]
            if not target_part:
                continue
            checked_links += 1
            resolved = os.path.normpath(os.path.join(os.path.dirname(p), target_part))
            if not os.path.exists(resolved):
                fail("%s has broken relative link: %s" % (rel, href))

    print("[AUDIT OK] Markdown docs UTF-8 & relative links (%d files, %d links)" % (len(md_files), checked_links))


def main():
    check_vs2008_files()
    check_csproj_files()
    check_i18n()
    check_cf35_redlines()
    check_docs()

    if ERRORS:
        print("\nAudit FAILED with %d error(s)." % len(ERRORS))
        return 1
    print("\nAll repository audit checks PASSED.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
