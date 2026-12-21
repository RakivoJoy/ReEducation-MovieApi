# Teacher quick check

Use the `identity-demo` profile with `MovieApiAuthDemo`. This check never saves a movie. For a fresh installation, follow [demo setup](demo-accounts.md) and provision only the teacher accounts.

Use your password manager to autofill the two logins shared privately for `https://localhost:7062`. Keep both tabs in the same browser profile.

1. Sign in at [Movies](https://localhost:7062/movies) as **testuser**. Open [My permissions](https://localhost:7062/api/me) in another tab. Expect `User` and `reviews.create`.
2. Open [Add a movie](https://localhost:7062/movies/create). Expect **Permission denied**.
3. Sign out in Movies and sign in as **testmoderator**. Refresh My permissions. Expect `Moderator` with `catalog.write`, `reviews.create` and `reviews.delete`.
4. Open Add a movie again. The form should load. Leave without saving, sign out and refresh My permissions. Expect HTTP 401.
