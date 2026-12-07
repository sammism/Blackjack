# Blackjack Test Server

This is a standalone test server for the Avalonia client. It implements the
connection/registration handshake and a simple playable blackjack round.

From the repository root, start it in one terminal:

```powershell
dotnet run --project BlackjackTestServer\BlackjackTestServer.csproj
```

The default port is `4254`, matching the GUI. To use another port:

```powershell
dotnet run --project BlackjackTestServer\BlackjackTestServer.csproj -- 4255
```

Start the GUI in a second terminal:

```powershell
dotnet run --project BlackJack\GUI_Examples\MyExistingApp\MyExistingApp.csproj
```

After connecting, enter `start` in the server terminal. The test server waits
for every connected player to place a bet before dealing. It also supports:

- `status` — show registered players and round state
- `reshuffle` — send the optional shoe-reshuffled event
- `quiz <id> [arguments]` — send a quiz event, for example `quiz 2 13`
- `quit` — stop the server
