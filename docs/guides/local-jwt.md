# Historical JWT exercise

The current application uses [Identity cookies](demo-accounts.md). [PR 46](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/46) preserves the separate JWT implementation. Use the [tested teacher guide](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/58d74d989fdd3cbb8e69ade85094c4169fe1a68b/docs/guides/local-jwt.md) from that snapshot.

```powershell
git fetch origin
git worktree add --detach ../MovieApi-jwt 58d74d989fdd3cbb8e69ade85094c4169fe1a68b
Set-Location ../MovieApi-jwt
dotnet tool restore
dotnet test -c Release
```

Run only one host at a time and keep the practice catalog separate from the Identity demo.
