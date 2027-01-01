# Deploying to the droplet

The artefacts for the hand-run first deploy (issue #54,
[phase5-spec.md](phase5-spec.md) task 8). Read
[phase5-droplet-survey.md](phase5-droplet-survey.md) first if you want the
reasoning behind any of this — this file only says what to do.

## The compose file

[docker-compose.yml](docker-compose.yml) is written for `/opt/kosync` on the
droplet — a separate compose project from `/opt/n8n`, joined to its
`n8n_demo` network as external, with no published port (Caddy reaches it by
container name; the DO firewall allows only 22, 443 and 3000 inbound).

Two values are placeholders because nothing in this repo can know them
ahead of time:

- `ADMIN_PASSWORD` — set to a strong password before the first
  `docker compose up`. It is seed-only (ADR 0006): it applies once, when the
  admin row is first created, and editing it afterwards does nothing.
- `ForwardedHeaders__KnownNetworks` — the `n8n_demo` subnet, read off the
  droplet with `docker network inspect n8n_demo` (the `Subnet` field under
  `IPAM`). Trusting the subnet rather than a single container's address is
  deliberate: a container on a user-defined bridge network can be
  re-assigned its address on restart.

Validate before copying it over:

```
docker compose -f docker-compose.yml config
```

## The Caddy block

Three lines, added directly to the box's existing `/opt/n8n/Caddyfile` — not
a file this repo owns, since that Caddyfile is already the box's shared edge
config (it already routes `hub.notrauto.org`), not n8n's private one:

```
kosync.notrauto.org {
    reverse_proxy kosync:8080
}
```

Apply it without restarting anything:

```
docker exec caddy caddy reload --config /etc/caddy/Caddyfile
```

Graceful — no downtime for n8n or ai-hub, because the Caddyfile is
bind-mounted into the `caddy` container rather than baked into its image.

**`/etc/caddy/Caddyfile`, not `/opt/n8n/Caddyfile`.** The bind mount is
`./Caddyfile:/etc/caddy/Caddyfile`, so the host path does not exist inside
the container and naming it makes the reload fail. Bare `caddy reload` fails
too: the official image's `WORKDIR` is `/srv`, which holds no Caddyfile.
Both of those were shipped here and both cost a failed deploy — see
[the Caddy reload trap](#the-caddy-reload-trap) below.

Then confirm the hostname is in the config Caddy is *running*, which is a
different thing from the file on disk:

```
docker exec caddy curl -sf localhost:2019/config/ | grep kosync.notrauto.org
```

## The Caddy reload trap

If the hostname is in the Caddyfile but **not** in the running config, the
symptom from outside looks exactly like a broken certificate: the TLS
handshake aborts with `tlsv1 alert internal error` and `no peer certificate
available`. It is not a certificate problem. Caddy aborts the handshake for
any SNI it does not serve, so an unrouted hostname and a hostname that was
never configured are indistinguishable from a client.

How to tell them apart in one command — compare against a hostname you know
is not configured:

```
echo | openssl s_client -connect <ip>:443 -servername nosuchhost.yourdomain 2>&1 | grep -i "peer certificate"
```

If your hostname and that nonsense one behave the same, the problem is
routing, not ACME. Reload with the correct config path above.

## First deploy order

Order matters — see [phase5-spec.md](phase5-spec.md#the-first-deploy-by-hand)
for the full sequence and why. In short: DNS record (grey cloud) → image tag
→ `docker compose up -d` and confirm healthy → Caddy block + reload → verify.

[first-deploy.sh](first-deploy.sh) walks all nine stages interactively and
checks each one before moving on, including the two that are easy to get
wrong and silent when you do: that the DNS record resolves **unproxied**, and
that `http://` **times out** rather than redirecting. It confirms before
every write to the droplet, backs the Caddyfile up before appending to it,
and fills the compose placeholders in a local temp file rather than editing
anything in place.

Overridable for a different host or a rebuild:

```
HOSTNAME_FQDN=kosync.example.org DROPLET_IP=203.0.113.10 \
  IMAGE_TAG=v2.1.0 ./docs/deploy/first-deploy.sh
```

Captured values, including the seeded admin password, go to
`~/.kosync-first-deploy.env` at mode 600 — deliberately outside the working
tree, since a `.env` beside the code is one `git add -A` away from being
published.

**Nothing here is verified until that first deploy runs.** `docker compose
config` validating and a reviewer being able to follow this file are as far
as a repo change can go.

## Updating a running deploy

For every deploy after the first, once the change is merged to `main`:

```
./docs/deploy/redeploy.sh
```

[redeploy.sh](redeploy.sh) tags `origin/main` as the next patch version
(override with `IMAGE_TAG`), waits for the image, then changes only the
`image:` and `restart:` lines of the droplet's compose file. It never copies
this repo's compose file over it, because that would replace the real admin
password and subnet with placeholders. Any other compose change has to be
applied by hand; the script prints it.

It asks before tagging, pushing, restarting the container and rebooting the
droplet. The reboot takes down everything on the box, not only kosync.

It confirms that rows present before the deploy are still there. That is not a
test of the pre-migration backup or the Destructive Migration gate, which run
only when a migration is pending (ADR 0009).
