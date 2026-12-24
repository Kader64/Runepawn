# Server for friends

Gives the server on this computer a temporary `https://….trycloudflare.com` address, so that friends can play from anywhere. It is an optional addition, meant only for test versions. Without the commands below the server works as if this folder did not exist.

It is free and needs no Cloudflare account, no domain and no open port on the router. Run all commands in the main folder of the repository, also in PowerShell.

## Turn on

1. Before the first time, save a copy of the database, while the server is running:

   ```
   docker compose exec postgres pg_dump -U runepawn -Fc -f /tmp/runepawn.dump runepawn
   docker compose cp postgres:/tmp/runepawn.dump ../runepawn-backup.dump
   ```

2. Start the tunnel. This restarts the server, so do it before a match, not during one:

   ```
   docker compose -f compose.yaml -f Cloudflare/compose.yaml up --build -d
   ```

3. After a few seconds read the address. It is in a frame and ends with `trycloudflare.com`:

   ```
   docker logs runepawn-tunnel-1
   ```

4. Open the address with `/health` at the end in a browser. It should say `Healthy`.
5. Send the address to your friends. In the test version of the game they tap the server address at the top of the first screen, paste the whole address with `https://`, run the test and close the panel. The game remembers it.

The address works as long as the computer, Docker and the tunnel are running. Every start of the tunnel gives a new address, which has to be sent again. The old way, over the home Wi-Fi, still works at the same time.

## Turn off

```
docker compose up -d --remove-orphans
```

This removes the tunnel and restarts the server without it. The address stops working at once and the accounts stay. To only close the tunnel, without a restart of the server, use `docker stop runepawn-tunnel-1`.

After a restart of the computer the tunnel stays off until you turn it on again.

## Remove from the project

1. Turn it off with the first command above.
2. Run `docker network rm runepawn_tunnel`, which deletes the empty network that stays in Docker.
3. Delete this folder.

Nothing else refers to it. The `TrustedProxy` setting and the limit of new accounts in the server are general and useful behind any proxy. Without the setting the first one does nothing.

## What is visible from the internet

- Only the game server. The tunnel is in a separate Docker network, in which there is no database, and the database has no open port.
- Anyone who knows the address can create a guest account, so give it only to friends. One address can send 120 logins a minute, and all players together can create 100 accounts an hour. After that, only new players have to wait.
- Cloudflare decrypts the traffic on its servers, as with every tunnel of this kind.

## Limits

Cloudflare offers these addresses [only for tests](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/do-more-with-tunnels/trycloudflare/): without a guarantee that they work, and with at most 200 requests at the same time. When a connection breaks, the game returns to the match by itself.

## When it does not work

| Problem | What to do |
| --- | --- |
| No address in the log, or errors about port 7844 | The network or a firewall blocks the tunnel. It needs outgoing connections to port 7844. |
| `/health` works in a browser on the computer, but not on a phone | Some networks block `trycloudflare.com`. Try mobile data. |
| `Pool overlaps with other one on this address space` | Another network already uses `10.213.77.0/29`. Change `10.213.77` in all places in `compose.yaml` in this folder. |
| The game says the version is not supported | The server and the game are from different versions. Update both. |
