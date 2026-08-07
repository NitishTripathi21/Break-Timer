# Signing

`BreakReminder-CodeSigning.pfx` is a **self-signed** code-signing certificate, kept in the repository so it survives a machine rebuild. Password: `BreakReminder`. It expires 7 August 2036.

## Read this before relying on it

**This certificate will not get the app into the Microsoft Store.** Store submissions need a certificate issued by a CA that Windows already trusts — DigiCert, Sectigo, GlobalSign and similar — and the certificate subject has to match the publisher name registered in Partner Center. A self-signed certificate satisfies neither, and it does nothing for SmartScreen either: SmartScreen builds reputation against a CA-issued identity.

What it *is* good for: proving the signing step works end to end, and letting you install a signed build on a machine that trusts the certificate.

**The private key is in this repository.** Anyone who can read the repo can sign code as `CN=NITSYS`. That is only acceptable while the repository is private. If this repository is public, either make it private or move the `.pfx` somewhere that is not.

## Signing a build

```powershell
powershell -ExecutionPolicy Bypass -File .\Packaging\Build-Installer.ps1 -SignCertificate .\Signing\BreakReminder-CodeSigning.pfx -SignPassword BreakReminder
```

Without those parameters the build produces an unsigned installer, exactly as before.

## Trusting it locally

To make Windows accept builds signed with this certificate on your own machine, import the public half into the trusted publishers and root stores. This affects only that machine:

```powershell
Import-Certificate -FilePath .\Signing\BreakReminder-CodeSigning.cer -CertStoreLocation Cert:\CurrentUser\TrustedPublisher
Import-Certificate -FilePath .\Signing\BreakReminder-CodeSigning.cer -CertStoreLocation Cert:\CurrentUser\Root
```

## When you buy a real certificate

Drop the `.pfx` in beside this one and pass its path and password to the build script. Nothing else changes.
