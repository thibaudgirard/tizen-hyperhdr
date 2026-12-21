# Du Mac au premier essai sur TV

## Compiler et tester

Installer le [SDK .NET 6.0.428](https://dotnet.microsoft.com/en-us/download/dotnet/6.0) pour l’architecture du Mac et Python 3. Le premier restore accède à NuGet. Le SDK .NET 6, en fin de support, sert uniquement à reproduire la chaîne de compilation historique. Les projets TV ciblent tizen50.

Depuis la racine du fork, avec `dotnet` dans le PATH, exécuter

```sh
dotnet --version
dotnet build tests/Tests.csproj -c Release
python3 tests/wire.py
./scripts/build.sh
(cd dist && shasum -a 256 -c SHA256SUMS)
```

Dans la copie de travail préparée sur ce Mac, on peut réutiliser le SDK et les paquets déjà téléchargés avec

```sh
export PATH="$PWD/.toolchain:$PATH" DOTNET_CLI_HOME="$PWD/.cache" NUGET_PACKAGES="$PWD/.cache/packages"
```

Le test ouvre exclusivement une socket sur 127.0.0.1 et un port éphémère. Le pair Python décode indépendamment l’inscription, les dimensions, le type, la durée et les pixels. Il coupe la première connexion et contrôle une seconde inscription. Le test C# vérifie aussi la matrice NV12, les quatre bords, le rejet de métadonnées et des paramètres invalides.

Le résultat installable est **dist/Overscan-HyperHDR-0.1.3.tpk**, construit depuis le projet UI pour fusionner les deux applications. Le TPK du sous-projet service est incomplet. Le script contrôle le manifeste fusionné, les assemblages, les notices et les empreintes référencées dans les signatures. Il ne valide pas la confiance accordée aux certificats par la TV.

## Signer et installer

1. Arrêter la synchronisation d’Overscan pour libérer la capture. Les deux paquets ont des identifiants distincts et peuvent rester installés.
2. Sur le téléviseur, ouvrir **Apps**, saisir **12345**, activer le mode développeur, saisir l’IP locale du **Mac d’installation**, puis redémarrer selon les instructions à l’écran. Le Pi est la destination vidéo et a une autre fonction.
3. Le build ordinaire est signé avec les certificats de test du SDK. La méthode documentée par [Overscan](https://github.com/burkben/Overscan/blob/main/docs/INSTALL.md) est de donner **une copie** du TPK à [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung/releases), de sélectionner le TV et le paquet local, puis de suivre la signature et l’installation. Le checksum fourni concerne le TPK avant toute nouvelle signature.
4. Si vous avez déjà un profil TV Samsung valide, vous pouvez utiliser le certificat auteur et le certificat distributeur autorisant le DUID de cette TV. Avec Tizen Studio et son extension Samsung Certificate, conservez ces certificats hors du dépôt. Le SDK du projet reconnaît les variables MSBuild `AuthorPath`, `AuthorPass`, `DistributorPath`, `DistributorPass`. Les exporter localement depuis votre gestionnaire de secrets puis relancer `./scripts/build.sh`. Le vérifier sur le téléviseur reste indispensable. Conserver la même clé auteur pour les mises à jour.
5. Pour installer ce dernier paquet déjà signé à l’aide du CLI Tizen et de SDB, connecter le Mac et la TV au même LAN, puis utiliser le nom de cible renvoyé par les outils. Si le gestionnaire de périphériques Samsung demande **Permit to install applications**, appliquer l’autorisation pour cette TV.

```sh
sdb connect IP_TV:26101
sdb devices
tizen install -n Overscan-HyperHDR-0.1.3.tpk -- dist
```

Cette commande suppose une seule TV connectée. En cas d’échec de certificat, vérifier le profil TV, le DUID, la date de validité et la clé auteur. Aucun accès root requis. Ne pas désinstaller Overscan pour résoudre un problème de signature du fork.

## Premier essai

- Sur le Pi, vérifier d’abord le ruban avec une couleur fixe HyperHDR. Relâcher cette source après le test. Activer le serveur **FlatBuffers**, port TCP **19400**, et autoriser la connexion depuis l’adresse de la TV. Ne pas exposer ce port sur Internet.
- Ouvrir **Overscan-HyperHDR**. Haut/bas choisit le champ, gauche/droite change sa valeur, les touches numériques permettent de saisir rapidement les octets, le port, la priorité et les FPS. Valider **Démarrer**, puis **Retour**. Rouvrir et sélectionner **Actualiser** pour consulter le dernier état. Pour modifier une session, choisir **Arrêter**, saisir les réglages, puis **Démarrer**. La mise sous tension du TV ne démarre pas automatiquement la diffusion.
- Vérifier dans HyperHDR l’origine **Overscan-HyperHDR** et sa priorité. Une autre entrée de priorité numérique plus basse peut prendre la main. Utiliser l’aperçu de l’entrée pour séparer les défauts de capture des défauts de câblage, d’ordre RGB/GRB ou de placement des LED.
- Un message **Image complète** ou **Couleurs de bord** suit une image acquittée. Pour suivre les transitions sans rouvrir le panneau, utiliser `sdb dlog | grep OverscanHDR` si le firmware donne accès aux journaux. L’aperçu doit montrer la source multimédia pendant la lecture. Le panneau peut lui-même modifier l’image observée.

## Recette sur le 75Q60R, firmware 1510.0

| Source | Overscan, selon vos essais | Fork 0.1.0 |
|---|---|---|
| YouTube natif | Fonctionne | À tester |
| Netflix natif | Fonctionne | À tester |
| Prime Video natif | Fonctionne | À tester |
| PS5 en HDMI, jeu | Fonctionne | À tester |
| Netflix sur PS5 | Fonctionne | À tester |
| Disney+ | Non testé | À tester |

Pour chaque ligne, noter le mode de capture, la résolution, les images/s confirmées, l’orientation des bords et les changements de couleur. En cas de refus sans mesureur disponible, aucun pixel vidéo exploitable ne peut être envoyé. Le succès de la version Hue ne démontre pas à lui seul la disponibilité de trames complètes.

1. Lire une mire à quatre bords distincts, puis du noir, du blanc et les primaires. Vérifier l’orientation dans l’aperçu puis sur le ruban.
2. Laisser jouer au moins 10 min après avoir fermé le panneau. Changer d’app et d’entrée HDMI. Vérifier l’absence de gel et noter les passages entre image et mesures de bord.
3. Couper la connexion au Pi pendant 15 s, puis la rétablir. Vérifier la réinscription à la même priorité et la reprise avec la scène actuelle. Arrêter depuis le panneau et vérifier que l’entrée est libérée.
4. Comparer 640 × 360 et 320 × 180 côté capture, puis 96 × 54 et 160 × 90 côté réseau. Filmer ensemble la TV et le mur lors d’une alternance noir/blanc pour mesurer la latence de bout en bout. Surveiller la charge du Pi, le débit et les images/s confirmées. La fréquence configurée est un plafond.
5. Tester une veille et un redémarrage. Vérifier la persistance des réglages, puis relancer manuellement. Consigner séparément toute restriction de service en arrière-plan du firmware.

## Vérifier la reprise par lancement à distance

1. Installer la version 0.1.2 en conservant la même identité de signature. Dans le panneau, sélectionner **Démarrer + reprise à distance**. Si une session tourne déjà, l’arrêter d’abord. Attendre les premières images dans HyperHDR et quitter le panneau.
2. Redémarrer la TV et laisser le panneau fermé. Lorsque la TV a retrouvé le réseau, lancer le panneau par SDB depuis la machine autorisée par le mode développeur de la TV. Sur le Mac du projet, SDB 4.2.36 a été extrait dans `.toolchain/sdb/data/tools/sdb`. Remplacer `IP_TV` par l’adresse de la télévision.

```sh
SDB="$PWD/.toolchain/sdb/data/tools/sdb"
TV="IP_TV"
"$SDB" connect "$TV:26101"
"$SDB" -s "$TV:26101" shell 0 was_execute org.overscan.hyperhdr.ui
```

Le 75Q60R a accepté le lancement du panneau et repris le flux avec la version 0.1.1. Le lancement direct du service a renvoyé `launch failed[400]` avec `was_execute` et `closed` avec `app_launcher`. Avec la version 0.1.2, vérifier que le panneau se ferme après la première image confirmée et que la source reste visible dans HyperHDR. Une touche de navigation garde le panneau ouvert. Après dix secondes sans confirmation, le panneau reste ouvert et affiche le dernier état disponible. La fermeture automatique peut aussi se produire si le panneau est ouvert manuellement et déclenche cette première reprise.

Après validation, un hôte permanent autorisé par le mode développeur peut lancer ces commandes lorsque Home Assistant détecte que la TV s’allume et que SDB est disponible. La version 0.1.2 attend toujours ce déclenchement externe après un redémarrage. Dans le panneau, **Arrêter** efface l’autorisation de reprise et **Démarrer** ouvre une session manuelle.

## Démarrage du service au boot (0.1.3)

La version 0.1.3 déclare `on-boot="true"` et `auto-restart="true"` sur le service. Confirmé sur le 75Q60R (QE75Q60RATXXC, firmware 1510.0) avec un certificat distributeur de niveau **partner** créé via Apps2Samsung : après coupure secteur, le service redémarre seul et la source réapparaît dans HyperHDR sans ouvrir le panneau ni lancer de commande SDB. Avec un certificat de niveau public, ces attributs peuvent être ignorés ou l’installation refusée. Le firmware n’expose pas `dlog` (`log_enable:disabled`) : vérifier le résultat dans HyperHDR. Le code du service n’a pas changé : au lancement, `OnCreate` relance la session enregistrée par **Démarrer + reprise à distance**.

1. Signer et installer la version 0.1.3. Noter tout refus d’installation lié au manifeste ou au niveau de privilège.
2. Dans le panneau, sélectionner **Démarrer + reprise à distance**, attendre les premières images dans HyperHDR, puis quitter le panneau.
3. Débrancher la TV au secteur pendant 30 s, puis la rallumer. Une simple veille ne suffit pas, car elle peut garder le processus. Ne pas ouvrir le panneau ni lancer de commande SDB.
4. Résultat positif : la source apparaît dans HyperHDR sans action. `sdb dlog | grep OverscanHDR` montre `Service lancé` peu après le démarrage.
5. Résultat négatif : rien n’arrive avant l’ouverture du panneau. Les attributs sont alors ignorés par le firmware. Revenir au déclenchement externe par SDB décrit ci-dessus.
