# Overscan-HyperHDR

Application Ambilight pour TV Samsung. Le service Tizen envoie des images RGB24 au serveur FlatBuffers de HyperHDR sur le réseau local. Le Raspberry Pi conserve le placement des LED, le lissage, la calibration et le pilotage des WS2812. Aucun pont Hue ni périphérique HDMI supplémentaire requis.

**Version 0.1.3 expérimentale.** Avec un certificat partner (Apps2Samsung), le service démarre seul au boot de la TV et reprend la session enregistrée par **Démarrer + reprise à distance** (confirmé sur le 75Q60R). Une reprise via le lancement du panneau SDB a été confirmée sur le Samsung 75Q60R avec la version 0.1.1. La version 0.1.2 ferme le panneau au premier acquittement de HyperHDR lorsqu’une reprise est en cours. Cette fermeture reste à vérifier sur la TV.

- [Compiler, signer, installer et tester](docs/GUIDE.md)
- [Analyse des trois dépôts et architecture](docs/ARCHITECTURE.md)
- [Licence MIT](LICENSE) et [notice MIT héritée](LICENSE.upstream)

Pour un premier essai, activer le serveur FlatBuffers sur le Pi, saisir son IPv4 dans le panneau TV et conserver le port 19400, la priorité 150, la capture 640 × 360, la sortie 96 × 54 et le plafond de 10 images/s. Démarrer puis utiliser Retour pour reprendre la lecture. Le service reste commandable en rouvrant le panneau.

Le mode **Image complète** transporte une réduction de la capture. Le mode **Couleurs de bord** transporte une image synthétique issue des mesures périphériques. Le second mode suffit pour le ruban mais son centre ne représente pas le contenu à l’écran. Le flux TCP circule en clair. Utiliser uniquement un LAN de confiance et limiter l’accès au port du Pi.
