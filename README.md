# NØVA — Boutique en ligne et back-office

Application web de commerce réalisée avec **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core**
et **SQL Server**. Elle réunit une vitrine e-commerce complète (catalogue, panier, commande,
compte client) et un back-office d'administration, avec une identité graphique sobre
(fond ivoire `#f5f3ed`, encre `#20221f`, accent brique `#b03a2e`) et une interface en français.

---

## Sommaire

1. [Fonctionnalités](#1-fonctionnalités)
2. [Architecture](#2-architecture)
3. [Prérequis](#3-prérequis)
4. [Installation](#4-installation)
5. [Base de données et migrations](#5-base-de-données-et-migrations)
6. [Lancement](#6-lancement)
7. [Comptes initiaux](#7-comptes-initiaux)
8. [Tests](#8-tests)
9. [Sécurité](#9-sécurité)
10. [Limites connues](#10-limites-connues)

## 1. Fonctionnalités

**Vitrine et catalogue**
- Fiche produit `/boutique/{slug}` : galerie avec zoom, fil d'Ariane, produits liés, badge
  « épuisé », données structurées JSON-LD et balises Open Graph / Twitter.
- Catalogue `/boutique` : recherche instantanée (suggestions AJAX au clavier), filtres
  (catégorie, prix, disponibilité, note), tris (dont *Mieux notés* et *Populaires*), puces de
  filtres actifs, pagination, URL partageable, état vide avec suggestions, tiroir de filtres mobile.
- Badges promotionnels, prix barrés et prix effectif calculés de façon centralisée.

**Panier et commande**
- Panier persistant : session pour le visiteur, base `CartItems` pour l'utilisateur connecté,
  fusion automatique du panier invité à la connexion.
- Mises à jour AJAX (plus/moins/retirer), mini-panier, frais de port (offerts dès 300 TND, sinon 8 TND),
  codes promo (remise en %, montant fixe, minimum d'achat, limites globales et par client).
- Commande : validation du téléphone tunisien et des 24 gouvernorats, paiement à la livraison ou
  carte bancaire, numéro `NOVA-AAAA-XXXXXX`, transaction, décrément du stock, e-mail de
  confirmation, frise de suivi et annulation avec remise en stock.

**Compte client**
- Profil, changement de mot de passe, mot de passe oublié / réinitialisation, adresses enregistrées,
  favoris (AJAX), avis vérifiés (1 par client et par produit, modérés), « me prévenir du retour en stock »,
  articles vus récemment (cookie).

**Marketing et éditorial**
- Prix promotionnels par article, newsletter à double opt-in (confirmation / désinscription).
- Pages À propos, Contact (message enregistré en base `ContactMessages` + e-mail), Livraison &
  retours, FAQ, CGV, Mentions légales ; pages d'erreur 404 et 500 personnalisées.

**Back-office (`/backoffice`, Area Admin)**
- Tableau de bord (KPI, ventes, stock, graphiques Chart.js) — le chiffre d'affaires est masqué
  pour le rôle *Manager*.
- Commandes : filtre par statut, détail, changement de statut, facture PDF (QuestPDF), exports CSV / Excel.
- Clients (CA, nombre de commandes), codes promo (CRUD), journal d'audit, galerie multi-images.

**SEO et performance**
- `sitemap.xml` dynamique (produits inclus), `robots.txt`, compression Brotli / gzip, cache de
  sortie sur les pages statiques et le sitemap, images `loading="lazy"` avec dimensions, lien
  d'évitement et navigateur au clavier.

**Confidentialité et confort**
- Bannière de consentement cookies, bouton retour en haut, bascule thème sombre (préférence locale),
  modales de confirmation, notifications *toasts*.

## 2. Architecture

```
ProductManagement_DB
├── Areas/Admin/     back-office (contrôleurs, vues, routage d'area sous /backoffice)
├── Controllers/     contrôleurs MVC fins (délèguent aux services)
├── Models/          entités EF Core + AppDbContext
├── Services/        métier : catalogue, panier, commande, promo, compte, back-office, SEO…
├── ViewModels/      modèles de formulaire / liste (validation par attributs + IValidatableObject)
├── Data/            configuration Fluent API, DbSeeder
├── Infrastructure/  gestion globale des erreurs, en-têtes de sécurité, filtre d'hydratation panier
├── Views/           vues Razor (Shop, Panier, Account, Home, Pages, Shared…)
└── wwwroot/         css, js, images, bibliothèques clientes

ProductManagement_DB.Tests
└── tests unitaires + intégration (xUnit, EF Core InMemory, WebApplicationFactory)
```

Les contrôleurs restent minces : la logique vit dans les services injectés (interfaces + DI) —
`IShopService`, `ICartService`, `IPromoService`, `ICheckoutService`, `IOrderService`,
`IWishlistService`, `IReviewService`, `IAddressService`, `IStockNotificationService`,
`INewsletterService`, `IAuditService`, `IAdminDashboardService`, `IInvoiceService`,
`IOrderExportService`, `IEmailSender`. Les lectures utilisent `AsNoTracking`, les écritures
`async/await`, et chaque POST est protégé par un jeton anti-falsification.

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

## 5. Base de données et migrations

La base est créée et mise à jour automatiquement au démarrage (`Data/DbSeeder.cs`). Pour le faire
manuellement :

```bash
dotnet ef database update --project ProductManagement_DB
dotnet ef migrations add NomDeLaMigration --project ProductManagement_DB
```

Migrations, dans l'ordre :

| # | Migration | Contenu |
|---|-----------|---------|
| — | `InitialCreate` | catalogue de base (articles, catégories, images) |
| — | `MajIdentity_Order_Migration` | ASP.NET Identity + commandes |
| 1 | `Phase1_Fiche_Boutique` | `Product.Slug` (index unique filtré) |
| 2 | `Phase2_Catalogue_Rating` | `Product.RatingAverage` / `RatingCount` |
| 3 | `Phase3_Cart_Promo` | `CartItems`, `PromoCodes` |
| 4 | `Phase4_Orders_Details` | détail de commande, statuts, numéro |
| 5 | `Phase5_Engagement` | adresses, favoris, avis, retours en stock |
| 6 | `Phase6_Promotions` | prix promo, limites de codes, newsletter |
| 7 | `Phase7_BackOffice` | audit, données du back-office |
| 8 | `Phase8_Content` | `ContactMessages` |

Le seeder crée les rôles, les comptes de l'atelier et un catalogue d'exemple (catégories,
articles, codes promo `NOVA10`, `BIENVENUE`, `FIDELITE`).

## 6. Lancement

```bash
dotnet run --project ProductManagement_DB
```

| Espace | Adresse |
|--------|---------|
| Boutique | <http://localhost:5078> |
| Back-office | <http://localhost:5078/backoffice> |
| HTTPS | <https://localhost:7130> |

## 7. Comptes initiaux

Créés uniquement en environnement *Development*, à partir de `appsettings.Development.json`
(section `Seed:Users`), et seulement s'ils n'existent pas déjà en base.

| Rôle | Identifiant | Droits |
|------|-------------|--------|
| Admin | `direction@atelier-nova.tn` | toutes les fonctions + back-office complet |
| Manager | `gestion@atelier-nova.tn` | gestion du catalogue et des commandes (sans chiffre d'affaires) |
| User | `amine.bensalah@gmail.com` | boutique, panier, commandes |

En production, ces valeurs doivent provenir de secrets ou de variables d'environnement ; si elles
sont absentes, aucun compte n'est créé.

## 8. Tests

```bash
dotnet test
```

**113+ tests** (xUnit) :

- **Panier** (`ListeCartTests`, `CartPricing`) : ajout, quantités, sous-total, seuil de port livraison.
- **Codes promo** (`PromoServiceTests`) : pourcentage, montant fixe, minimum d'achat, inactivité,
  expiration, limites globales et par client, annulations ignorées, plafonnement au sous-total.
- **Commande** (`CheckoutServiceTests`) : panier vide, produit absent, stock insuffisant (sans
  décrément), création + numéro + décrément, calcul des totaux, prix promo, e-mail de confirmation,
  échec d'e-mail non bloquant.
- **Formulaires** (`FormValidationTests`) : téléphone tunisien, gouvernorats, mode de paiement,
  validations croisées (`IValidatableObject`).
- **Intégration HTTP** (`WebIntegrationTests`, `SitePagesIntegrationTests`) : pages publiques et
  protégées, JSON du panier, droits d'accès, pages éditoriales, `sitemap.xml`, `robots.txt`.

## 9. Sécurité

- Jeton anti-falsification sur l'ensemble des POST (validation globale + `[ValidateAntiForgeryToken]`).
- Formulaires liés à des ViewModels dédiés (jamais de liaison directe aux entités).
- Requêtes EF Core paramétrées ; aucune requête SQL construite par concaténation.
- Images : nom généré (GUID), type réel et taille (2 Mo) vérifiés, nom de fichier sécurisé.
- Mots de passe hachés par ASP.NET Identity ; verrouillage après plusieurs échecs.
- Cookie d'authentification `HttpOnly` + `SameSite=Lax` ; autorisations par rôle sur les écritures.
- En-têtes de sécurité (nosniff, X-Frame-Options, Referrer-Policy, Permissions-Policy).
- Aucun secret en code : comptes et chaînes de connexion via configuration / secrets.

## 10. Limites connues

- **Redimensionnement d'image** non implémenté (la validation type / taille / signature l'est).
- **Mode sombre** partiel : il ajuste les fonds et textes principaux, certains composants
  conservent leur palette claire.
- **Cache serveur du catalogue** volontairement désactivé (le bandeau panier est personnalisé par
  session) ; la compression s'applique en revanche à toutes les réponses.
- Les **e-mails** sont journalisés en console (`ConsoleEmailSender`) : aucune passerelle SMTP réelle
  n'est branchée.
