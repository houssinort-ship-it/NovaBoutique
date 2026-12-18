# NØVA — Gestion des articles

Application web de gestion de catalogue réalisée avec **ASP.NET Core MVC (.NET 10)** et
**Entity Framework Core** sur **SQL Server**.

Elle couvre la gestion complète des articles et des catégories, un espace client avec panier
et commandes, une administration des comptes et des rôles, ainsi qu'un tableau de bord de suivi
du stock.

---

## Sommaire

1. [Fonctionnalités](#1-fonctionnalités)
2. [Architecture](#2-architecture)
3. [Prérequis](#3-prérequis)
4. [Installation](#4-installation)
5. [Base de données](#5-base-de-données)
6. [Lancement](#6-lancement)
7. [Comptes de démonstration](#7-comptes-de-démonstration)
8. [Tests](#8-tests)
9. [Sécurité](#9-sécurité)

## 1. Fonctionnalités

**Catalogue**
- Création, modification, consultation et suppression d'articles et de catégories
- Photo d'article (JPG, PNG, GIF ou WEBP, 2 Mo maximum) avec aperçu avant envoi
- Recherche par nom ou catégorie, filtres (prix, disponibilité) et tri
- Pagination de la liste des articles
- Suivi du stock avec seuil d'alerte et badges « stock faible » / « rupture »
- Export de la liste au format CSV et Excel
- Suppression douce : un article supprimé est conservé en base mais retiré du catalogue

**Espace client**
- Inscription, connexion et déconnexion
- Panier persistant par visiteur (ajout, quantité, retrait) mis à jour sans rechargement
- Passage de commande avec vérification du stock et page de confirmation
- Historique « Mes commandes »

**Administration**
- Rôles `Admin`, `Manager` et `User`, création et modification des rôles
- Attribution des utilisateurs à un rôle
- Liste des comptes et de leurs rôles
- Tableau de bord : chiffres clés, valeur du stock, ruptures, répartition par catégorie

## 2. Architecture

```
ProductManagement_DB
├── Controllers/     contrôleurs MVC (fins, ils délèguent au métier)
├── Models/          entités EF Core, AppDbContext, repositories
├── Services/        règles métier : catalogue, commande, recherche, export, images
├── ViewModels/      modèles de formulaires et de listes (validation par attributs)
├── Data/            configuration Fluent API et données initiales
├── Infrastructure/  gestion globale des erreurs, en-têtes de sécurité
├── Views/           vues Razor (Shared, Product, Category, Panier, Account, Admin, Home)
└── wwwroot/         css, js, images, bibliothèques clientes

ProductManagement_DB.Tests
└── tests unitaires et tests d'intégration (xUnit)
```

Le projet suit une séparation classique en couches : les contrôleurs ne contiennent pas de
logique métier, les accès aux données passent par les *repositories*, et les règles
(validation, stock, suppression d'une catégorie utilisée…) sont regroupées dans les services.

## 3. Prérequis

- .NET SDK 10 (cible `net10.0`)
- SQL Server LocalDB (installé avec Visual Studio) ou une instance SQL Server
- Optionnel : `dotnet-ef` pour gérer les migrations

```bash
dotnet tool install --global dotnet-ef --version 10.*
```

## 4. Installation

```bash
git clone <url-du-depot>
cd ProductManagement_DB
dotnet restore
```

La chaîne de connexion se trouve dans `ProductManagement_DB/appsettings.json` :

```json
"ConnectionStrings": {
  "ProductDBConnection": "server=(localdb)\\MSSQLLocalDB;database=ProductManagementDB;Trusted_Connection=true;TrustServerCertificate=true"
}
```

Pour ne pas la versionner :

```bash
cd ProductManagement_DB
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:ProductDBConnection" "server=...;database=...;user id=...;password=..."
```

## 5. Base de données

La base est créée et mise à jour automatiquement au démarrage de l'application.
Pour lancer les migrations manuellement :

```bash
dotnet ef database update --project ProductManagement_DB
```

Après une modification du modèle :

```bash
dotnet ef migrations add NomDeLaMigration --project ProductManagement_DB
dotnet ef database update --project ProductManagement_DB
```

Les rôles, les comptes de démonstration et un catalogue d'exemple (4 catégories, 12 articles)
sont créés au premier lancement par `Data/DbSeeder.cs`.

## 6. Lancement

```bash
dotnet run --project ProductManagement_DB
```

| Profil | Adresse |
|--------|---------|
| HTTP | <http://localhost:5078> |
| HTTPS | <https://localhost:7130> |

## 7. Comptes de démonstration

Créés uniquement en environnement *Development*, à partir des valeurs de
`appsettings.Development.json` (section `Seed:Users`).

| Rôle | Identifiant | Mot de passe | Droits |
|------|-------------|--------------|--------|
| Admin | `admin@nova.local` | `Admin2027` | toutes les fonctions + administration |
| Manager | `manager@nova.local` | `Manager2027` | gestion des articles et catégories |
| User | `user@nova.local` | `Client2027` | consultation, panier, commandes |

En production, ces valeurs doivent être fournies par des secrets ou des variables
d'environnement ; si elles sont absentes, aucun compte n'est créé.

## 8. Tests

```bash
dotnet test
```

Les tests couvrent le panier (ajout, quantités, sous-total), la validation des formulaires,
les règles métier (catégorie utilisée, stock insuffisant, suppression douce) et les parcours
HTTP principaux (pages publiques, pages protégées, réponse JSON du panier, droits d'accès).

## 9. Sécurité

- Jeton anti-falsification sur l'ensemble des formulaires (validation globale)
- Formulaires liés à des ViewModels dédiés (pas de liaison directe aux entités)
- Requêtes EF Core paramétrées, aucune requête SQL construite par concaténation
- Noms de fichiers d'images générés (GUID) et vérification du type réel du fichier
- Mots de passe hachés par ASP.NET Identity, verrouillage après 5 tentatives
- Cookie d'authentification `HttpOnly` + `SameSite=Lax`
- En-têtes de sécurité HTTP (nosniff, X-Frame-Options, Referrer-Policy, Permissions-Policy)
- Autorisations par rôle sur les actions d'écriture
