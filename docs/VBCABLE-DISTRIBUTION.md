# VB-CABLE distribution / Distribution de VB-CABLE

Official references, reviewed 2026-12-28:
- https://vb-audio.com/Services/licensing.htm — specific section "VB-CABLE Distribution with another product".
- https://shop.vb-audio.com/en/content/3-Terms-of-use — general terms, distributor licenses.
- https://vb-audio.com/Cable/ — standard driver download and restart instructions.

VB-Audio expressly permits standard VB-CABLE packages to be distributed unchanged and embedded in another installer, including freeware, if users can identify VB-CABLE and have an opportunity to contribute. Professional deployments where users cannot independently identify or contribute require appropriate paid licenses. A+B and C+D are excluded. The included 2024 readme has a general author-agreement requirement for integration; the current official licensing page supplies express conditional permission. If the published licensing page changes or a commercial deployment is contemplated, obtain written clarification from VB-Audio before release. Isolate EQ is MIT; VB-CABLE is not.

VB-Audio autorise explicitement l’intégration du paquet VB-CABLE standard intact à un installateur, si l’utilisateur peut l’identifier et contribuer. Le readme de 2024 demande un accord pour l’intégration ; la page officielle actuelle donne cette permission sous conditions. Les pilotes A+B et C+D sont exclus. Les déploiements professionnels sans possibilité d’identifier le produit et de contribuer nécessitent des licences adaptées. Si les conditions changent ou pour un déploiement commercial, demander confirmation écrite avant diffusion. Le code Isolate EQ est MIT ; VB-CABLE ne l’est pas.

## Package / Paquet
- Source: https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip
- Original archive SHA-256: bc44e8974191a5a2427d6c979e2dab08dbb09925f3f435dfa2f0ba3e45b6eb90
- x64 setup SHA-256: 734c35dfa6d98f48782a451633ceb471166ec70d60482fd89a1123d0ee3c4f41
- Signer embedded in original executable: BUREL VINCENT Entrepreneur individuel (GlobalSign).
- VB-CABLE is a donationware, all contributions are welcome: https://www.vb-cable.com / https://vb-audio.com/Services/licensing.htm.

The hash is a local pin for the exact official HTTPS download, not a publisher-provided hash. The archive is embedded unmodified. At runtime the Windows signature must be Valid and the expected signer must match; otherwise Isolate EQ does not launch the installer. No silent install, no disabled security controls, no new custom driver, no auto reboot. The ordinary driver installer manages driver setup; direct routing is still manual. Isolate EQ uninstallation leaves the driver in place.
