# Angelica's Garden: Portfolio (redesign)

A calm, light-green, mother-nature redesign of the ASP.NET Core 10 MVC + PostgreSQL student portfolio.
Everything you could click before still works, and there is now a **public viewer** so anyone can look at a
student's courses and projects, while **only the owner can change them**.

## What is new

**Look and feel**
- Soft painted nature backgrounds (misty dawn, noon meadow, mist valley) with slowly falling leaves.
  They are generated artwork in `wwwroot/img/scenes`, so no stock photos are needed.
- A white-bordered frosted-glass frame, an image-filled headline that crosses the glass panel, and a slanted
  strip of project cards with arrows and diamond pager on the Home page.
- Login and Register are glass "cards" with pill-shaped fields and icon chips. They are the first page of the site, as before.
- Self-hosted fonts (Fraunces and Manrope) and a small SVG icon set: no CDN, no Bootstrap (the old `wwwroot/lib/bootstrap` folder is gone).
- Works on phones (the menu collapses behind a button), respects "reduce motion", and prints cleanly.

**Navigation: everything is connected**

| Menu item | Goes to | Who |
|---|---|---|
| Home | `/Home` | signed in |
| Courses | `/Courses` (add, edit, delete your courses) | signed in |
| Projects | `/Projects` (add, edit, delete your projects, filter by course) | signed in |
| Profile | `/Auth/Profile` (and `/Auth/EditProfile`) | signed in |
| About | `/Home/About` | everyone |
| Explore | `/Explore` (the public viewer) | everyone |
| Logout | signs out, back to the login page | signed in |

Visitors who are not signed in see Explore, About, Login and "Join the garden". Cards, breadcrumbs, hero buttons
and the footer link the pages to each other too (for example Home → a project → its course → the owner's public page).

**Public viewer (read only)**

| Page | URL |
|---|---|
| All gardeners (with search) | `/Explore` |
| One person's portfolio | `/u/{username}` |
| One course | `/u/{username}/courses/{id}` |
| One project (photos, links, video) | `/u/{username}/projects/{id}` |

Visitors see names, bios, courses and projects. They never see an e-mail address or any Edit / Delete / Add button.
This is enforced on the server, not just hidden: every edit/delete request is filtered by the signed-in user's id,
so changing someone else's course or project returns 404 even if the address is typed by hand.

## Run it

1. **Connection string** (User Secrets are already set up in the project; run this inside the `Portfolio` folder):
   ```
   dotnet user-secrets set "ConnectionStrings:Portfolio" "Host=localhost;Port=5432;Database=YOURDB;Username=YOURUSER;Password=YOURPASSWORD"
   ```
2. **Database**
   - *New database:* run `sql/schema.sql` once. (It drops and recreates the `portfolio` schema, so do not run it on data you want to keep.)
   - *Database you already use:* do nothing. When the app starts it upgrades the database automatically
     (`sql/migration_add_course_owner.sql` has the same steps if you prefer to run them yourself).
     Courses that already exist are given to the **first account** (the original owner), and their projects follow them.
   - *Optional demo data:* register an account first, then run `sql/seed.sql`.
3. `dotnet run`, then open the address shown in the console. The login page opens first.

## Things worth knowing

- A course belongs to one user and a project belongs to the user who owns its course. The same course code (e.g. `PROGIT1`)
  can be used by different people.
- Usernames use letters, numbers, dots, dashes and underscores (no spaces), because they appear in the public address `/u/username`.
- A course that still has projects cannot be deleted. The app says so and asks you to remove or move the projects first.
- Uploaded project photos are saved to `wwwroot/uploads`, as before. Only `http(s)` links and `/uploads/...` files are shown as images.
- If the database is empty or unreachable the site still starts and the console explains what to do.

## How it was checked

The pages were exercised in a real browser with an automated script (118 checks): visitor read-only access, a second
account trying to edit or delete the first account's work (all refused), over-posting, validation messages, every menu item
on desktop and phone, the project/course create-edit-delete flows with photo upload, the confirmation dialog,
and an upgrade of a database built with the original schema.

One honest caveat: in the sandbox where this was built, NuGet downloads were blocked, so I could not fetch the real
`Npgsql` package. I compiled and ran the app against a small stand-in for it that I wrote for testing only. It is **not** in
this download: `Portfolio.csproj` still references `Npgsql 11.0.0` exactly as before. Please run `dotnet build` once on your machine; the data code
only uses ordinary Npgsql calls, so I expect it to build as is.
