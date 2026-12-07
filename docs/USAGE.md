# Using osducs

A guide to the parts you meet every day. The full command list is in
[COMMANDS.md](COMMANDS.md); `osducs <noun> --help` is the authority.

## Configuration

`osducs` reads the **Python CLI's profiles**, so if you already use `osducli` there is
nothing to set up:

```bash
osducs status
```

```
https://<instance>.energy.azure.com  partition dev
Service         Status  Version          Build
--------------  ------  ---------------  ------------------------
crs-catalog     ok      0.29.2-SNAPSHOT  2026-08-05T09:49:35.371Z
crs-conversion  ok      0.29.2-SNAPSHOT  2026-08-05T09:49:28.770Z
storage         ok      0.29.4-SNAPSHOT  2026-08-05T19:04:12.267Z
wellbore-ddms   ok      0.29
...            (14 services in all)
```

That first line is deliberate: with a default profile in play, which environment you are
talking to is no longer visible on the command line.

### Choosing the environment

```bash
osducs config add test      # create a profile, asking for any setting not given as a flag
osducs config list          # every profile, with its source, server and partition
osducs config use test      # make one the default for every later command
osducs config show          # what is in effect now, and which files were read
```

osducs keeps its own files in `~/.osdu/`: each profile as `<name>.json`, and the selection in
`state.json`. It reads the Python CLI's profiles in `~/.osducli/` but **never writes there** —
migration runs from that tool to this one, and neither should quietly change the other.

Until you run `osducs config use`, osducs follows whatever profile the Python CLI has
selected, so an existing user starts in the environment they already work in. After that the
two are independent: `config use` records osducs's choice only, and says so.

A profile is validated before it is selected — a config that does not parse is refused at the
moment you choose it, rather than breaking the next command you run.

### Creating and migrating profiles

`osducs config add <profile>` writes `~/.osdu/<profile>.json`. In a terminal it asks for each
required setting that was not given; in a script, a missing one is an error naming its flag.

| Flag | Setting |
|---|---|
| `--server` | OSDU base URL |
| `--partition` | data partition ID |
| `--authority` | Entra ID authority, `https://login.microsoftonline.com/<tenant-id>`; for `oidc_client_credentials`, the provider's issuer, such as `https://<keycloak-host>/realms/<realm>` |
| `--client-id` | the app registration to sign in through — for a browser sign-in it must allow public-client sign-in with redirect URI `http://localhost` |
| `--scopes` | OAuth scopes, space-separated |
| `--authentication-mode` | `msal_interactive`, as you through a browser (the default); `msal_non_interactive`, as the application with a client secret — see [Signing in as an application](#signing-in-as-an-application); `azure`, through `az login` or an identity Azure provides — see [Signing in through Azure](#signing-in-through-azure); or `oidc_client_credentials`, as the application with a client secret against another OpenID Connect provider such as Keycloak — see [Signing in to a community instance](#signing-in-to-a-community-instance) |
| `--user` | optional default account |
| `--from <profile>` | copy every setting from an existing profile; flags override what is copied |
| `--force` | replace a profile of the same name |

`--from` is also the migration: `osducs config add dev --from dev` copies the Python profile
`dev` into `~/.osdu/dev.json`, which then wins wherever `dev` is read — including when it is
the profile the Python CLI has selected. The Python profile is left in place, and
`config list` shows it as overridden. Keys osducs does not use, such as the `*_url` entries
and the ACL defaults, are named rather than copied. A profile's `authentication_mode` and
`client_secret` are copied; one with a mode osducs does not have, such as `refresh_token`, is
refused until `--authentication-mode` chooses one it does.

A profile created on a machine with no other configuration — no profile osducs would read by
default, no selection that still exists, and no `OSDU_*` variables — is selected. That makes it
osducs's own selection, so if the only selection was a Python CLI one naming a deleted profile,
osducs stops following that tool from then on. Otherwise `config add` never
changes which environment you are on.

A JSON profile looks like this:

```json
{
  "Osdu": {
    "Server": "https://<instance>.energy.azure.com",
    "DataPartitionId": "dev",
    "Authority": "https://login.microsoftonline.com/<tenant-id>",
    "ClientId": "<app-id>",
    "Scopes": "https://energy.azure.com/.default openid",
    "AuthenticationMode": "msal_interactive",
    "User": "name@equinor.com"
  }
}
```

`User` is optional, and so is `AuthenticationMode`: a profile without one signs in through a
browser. A profile that signs in as an application also has a `ClientSecret`. osducs writes
every profile readable only by you. It has no export back to the Python format: a profile
osducs writes holds only the settings osducs uses, and the Python CLI needs more than those.

`-c <profile>` still overrides the default for a single command.

### Where settings come from

Later sources win:

| Source | Notes |
|---|---|
| `~/.osducli/config` | the Python CLI's default profile |
| `~/.osdu/config.json` | this CLI's own default file, if you have one |
| the selected profile | from `~/.osdu/state.json` once `osducs config use` has been run, otherwise the profile the Python CLI's `~/.osducli/state` names |
| `OSDU_*` environment variables | `OSDU_SERVER`, `OSDU_DATA_PARTITION_ID`, `OSDU_AUTHORITY`, `OSDU_CLIENT_ID`, `OSDU_SCOPES`, `OSDU_USER`, `OSDU_AUTHENTICATION_MODE`, `OSDU_CLIENT_SECRET` |
| `--config` | an explicit profile name or file path |

A profile name is looked up in both directories, `~/.osducli/<name>` and then
`~/.osdu/<name>.json`, so an osducs profile wins over a Python profile of the same name.

```bash
osducs status -c prod          # a profile from ~/.osducli/
osducs status -c ./my.json     # a path; format detected from content, not extension
```

`OSDU_CONFIG_DIR` relocates osducs's own directory. `OSDUCLI_CONFIG_DIR` relocates the Python
CLI's, the same variable that tool reads.

The authentication mode and client secret are the exception to layering: they come from the
profile in effect, or the environment, and never from a file beneath it. A default `config`
file set to `msal_non_interactive` would otherwise turn a profile without a mode into an
application sign-in with that file's secret.

Only these values are used: server, data partition, authority, client id, scopes, user,
authentication mode and client secret. The per-service `*_url` entries in a profile are
**ignored** — this CLI derives each base path from the service's own OpenAPI spec, and
honouring the profile would double the version segment. See
[COMMAND-GRAMMAR.md](COMMAND-GRAMMAR.md).

## Signing in as a particular account

If you have more than one account — a normal one and a separate privileged one is the usual
reason — say which you mean:

```bash
osducs record search -k "osdu:wks:master-data--Well:*" --user azure@equinor.com
```

To avoid typing it every time, put it in the config profile beside the environment it belongs
to — `"User"` in a JSON profile, or `user` in a Python one:

```json
{ "Osdu": { "User": "azure@equinor.com" } }
```

`osducs config add <profile> --user azure@equinor.com` writes it for you.

`--user` overrides it, and `OSDU_USER` works for a shell session.

The setting has to be in the profile that is **selected** — `osducs config show` lists which
files were actually read. A default written into a profile you are not using has no effect and
gives no sign of it.

To see what you are signed in as:

```bash
osducs account list
```

```
Account            In use
-----------------  ------
normal@equinor.com
azure@equinor.com  yes
```

Advisories from `account list` — nothing signed in, or a selected account that is not —
go to stderr, so `--output json` stays parseable while the remark still reaches you.

**With more than one account signed in and no choice made, commands stop and list them
rather than pick one.** That is deliberate. The accounts differ in what they can see and
change, and the difference is invisible in the output — a command that quietly ran as the
wrong identity looks exactly like one that ran as the right one.

The account you name does not have to be signed in yet. The browser will open on it, and if
you sign in as somebody else the command fails rather than use them.

## Signing in as an application

Some environments are reached as an application rather than a person — an admin app
registration, or a pipeline. The Python CLI calls this `authentication_mode =
msal_non_interactive`, and osducs reads its profiles that say so: the client secret in the
profile signs in, with no browser and no account.

To make an osducs profile of one, copy it or create it:

```bash
osducs config add test_admin --from test_admin
osducs config add ci --from dev --authentication-mode msal_non_interactive
```

The secret is copied with `--from`, or asked for without being shown. It is never an option,
which would leave it in your shell history. Leave the prompt blank, or run without a terminal,
and the profile is written without one; the secret then comes from `OSDU_CLIENT_SECRET` when
the profile is used, which is the way for a pipeline:

```bash
OSDU_CLIENT_SECRET="$SECRET_FROM_THE_VAULT" osducs -c ci record search --kind "…"
```

An application signs in with a single scope, its resource's `/.default`. Copying a browser
profile removes `openid` and the other scopes that ask about a person, and says so; scopes
naming more than one resource, or none, are refused until `--scopes` gives the one meant.
A default account copied from a browser profile is left behind for the same reason.

`osducs config show` says whether a secret is set, never what it is, and on Linux and macOS
points out a profile holding one that other users on the machine can read. osducs writes its
own profiles readable only by you — a file mode of 600, or on Windows an access list naming
only you — and the Python CLI restricts only the profiles it wrote.

An application has no accounts to choose between, so `--user` is refused with such a profile,
and `account list` says so rather than listing the browser sign-ins.

The Python CLI's other modes — `refresh_token`, and those named after a cloud provider other
than Azure — are not supported. A profile using one is refused with that said, rather than
signed in through a browser instead. For a Keycloak instance, see
[Signing in to a community instance](#signing-in-to-a-community-instance).

## Signing in to a community instance

Community (CIMPL) OSDU instances sign in through Keycloak, not Entra ID. `oidc_client_credentials`
signs in to any OpenID Connect provider as an application with a client secret. The authority is
the provider's issuer, for Keycloak `https://<keycloak-host>/realms/<realm>`; osducs reads the
token endpoint from the issuer's discovery document. A Postman environment for such an instance
holds the values: `HOSTNAME`, `data-partition-id`, `CLIENT_ID`, `Scope`, and the realm at the
start of `Token_Fetch_URL`.

```bash
osducs config add cimpl --server https://<instance> --partition osdu \
  --authority https://<keycloak-host>/realms/osdu --client-id <client-id> \
  --scopes "openid profile email" --authentication-mode oidc_client_credentials
osducs status -c cimpl
```

The client secret is handled as for `msal_non_interactive`: asked for without being shown, copied
with `--from`, or given in `OSDU_CLIENT_SECRET`. The scopes are sent as they are, since only
Entra ID insists on a single `/.default`. As with any application sign-in, there is no account to
choose, and a token is fetched once per command and not kept on disk.

The Python CLI has no such mode, so it cannot use these profiles.

## Signing in through Azure

`azure` signs in the way the Azure tools do, so the profile holds no secret and needs no app
registration of its own. As a person you sign in once with the Azure CLI:

```bash
az login --tenant <tenant-id>
osducs config add dev-az --from dev --authentication-mode azure
osducs -c dev-az account list
```

```
Account                                  In use
---------------------------------------  ------
name@equinor.com, through the Azure CLI  yes
```

In a pipeline, or a job running on Azure, the same profile signs in as the identity it already
has. osducs tries these in order and uses the first that is there:

1. `AZURE_TENANT_ID`, `AZURE_CLIENT_ID` and `AZURE_CLIENT_SECRET` — an application's secret,
   kept in the pipeline's secret store rather than a file.
2. A workload identity, such as a federated GitHub Actions or Kubernetes identity.
3. The managed identity of the Azure machine it runs on.
4. The Azure CLI, after `az login`, or `azure/login` in a pipeline.

Visual Studio, VS Code, Azure PowerShell and the other places an Azure account can be signed
in are deliberately not tried: any of them may hold some account, and osducs does not pick an
identity by accident. `AZURE_TOKEN_CREDENTIALS` narrows the list further: `prod` for the
first three, `dev` for the Azure CLI, or one of them by name, such as
`AZURE_TOKEN_CREDENTIALS=AzureCliCredential`. A value naming a source osducs leaves out is
refused rather than used.

The profile's authority names the tenant, so the Azure CLI is asked for a token from that tenant
whichever one it used last. Its scope names the resource, reduced to one `/.default` as for an
application; a profile with no scope uses `AZURE_RESOURCE_ID`, as the Python CLI did. There is
no client ID: `config add` leaves one copied from a browser profile behind.

The Azure CLI has one active account for every tool that uses it, so `az login` as an admin
account for one task would otherwise make every `azure` profile act as admin. A profile's
`user` therefore stays, as the account its commands are checked against: Azure still chooses
who signs in, and a command signed in as anyone else is refused before it sends anything.

```
error: This profile is for name@equinor.com, but Azure signed in as admin@equinor.com, through the Azure CLI. Sign in as name@equinor.com with `az login`, or remove `user` from the profile.
```

`--user` does the same for one command. `OSDU_USER` is not checked: exported for some other
profile, it says nothing about this one. Without a `user`, whoever Azure signs in as is used,
and `account list` shows who that is, or the mismatch.

Whether a token from the Azure CLI is accepted depends on the environment's app registration.
`https://energy.azure.com/.default` is asked for the shared Azure Data Manager for Energy
resource; an instance with an app registration of its own must have consented to the Azure CLI,
or the sign-in fails with `AADSTS65001` — see [TROUBLESHOOTING.md](TROUBLESHOOTING.md).

## Output

Table by default, JSON on request:

```bash
osducs record search --kind "osdu:wks:master-data--Well:*" --limit 5
osducs record search --kind "osdu:wks:master-data--Well:*" --limit 5 -o json | jq '.[].id'
```

Which columns appear is chosen per command, and for search you choose them yourself:

```bash
osducs record search --kind "osdu:wks:master-data--Well:*" -f id -f data.FacilityName
```

```
Id                                                      FacilityName
------------------------------------------------------  ----------------
dev:master-data--Well:86cade7a137a4a68b334145844d7eed0  FR SOULTZ (4616)
```

`--returned-fields` is server-side, so it also cuts what crosses the wire. Column headers are
the last dotted segment; values that are not scalars print as compact JSON. Fields an index
augmenter adds, such as `data.Equinor.FieldId`, come back as single keys with dots in them and
are shown the same way; asking for their common prefix, `data.Equinor`, gathers them into one
column.

## Finding things

The Search service is the way in. Storage's kind-scoped query needs entitlements many users
do not have.

```bash
# what kinds exist, and how many of each
osducs record aggregate --kind "osdu:wks:*:*" --by kind

# wells whose name starts GB
osducs record search --kind "osdu:wks:master-data--Well:*" --query 'data.FacilityName:GB*'

# an exact phrase
osducs record search --kind "osdu:wks:master-data--Well:*" --query 'data.FacilityName:"GB 211/23-A8"'

# newest first
osducs record search --kind "osdu:wks:master-data--Well:*" --sort-by id --sort-order DESC

# how many really match — without this the count stops at 10000
osducs record search --kind "osdu:wks:master-data--Well:*" --limit 1 --track-total-count
```

Wildcards work per segment, and `…--Well:*` is better than pinning a version: a kind usually
has records against several schema versions, and pinning one silently misses the rest.

### More than 1000 results

Search answers at most 1000 records a request, and `--offset` cannot reach past the first
10,000. Ask for more and osducs pages through Search's cursor for you:

```bash
# the first 25,000
osducs record search --kind "osdu:wks:work-product-component--WellLog:*" --limit 25000 -f id

# every match
osducs record search --kind "osdu:wks:work-product-component--WellLog:*" --all -f id -o json > welllogs.json
```

Pages of 1000 are fetched one after another, with progress on stderr when it is a terminal
(`Fetched 12,000 of 61,042`), and joined into one table or one JSON array. All 61,042
WellLogs on dev took about 12 seconds with `-f id`. Name the fields you need: without `-f`,
every record arrives whole. `--offset` cannot be combined with this, since the cursor starts
at the first match, and `--all` cannot be combined with `--limit`.

### Counting

`record aggregate` answers "how many of each", which `search` cannot:

```bash
osducs record aggregate --kind "osdu:wks:master-data--*:*" --by legal.legaltags
osducs record aggregate --kind "osdu:wks:master-data--Well:*" --by acl.owners
```

Only keyword-indexed fields can be aggregated. On ADME dev that means envelope fields —
`kind`, `type`, `namespace`, `authority`, `source`, `legal.legaltags`, `acl.owners`,
`acl.viewers`, `createUser` — and **not** `data.*`.

To count the records indexed with a warning or without a schema, per kind, use
[`index status`](#counting-records-indexed-with-a-problem).

### By location

```bash
osducs record search --kind "osdu:wks:master-data--Well:*" \
    --spatial-field data.SpatialLocation.Wgs84Coordinates \
    --near 48.935251,7.865344 --within 50000
```

`--bbox TOPLAT,TOPLON,BOTTOMLAT,BOTTOMLON` is the rectangle form. Note top-left first, so the
latitudes descend.

## Reading one record

```bash
osducs record get --id "dev:master-data--Well:86cade7a137a4a68b334145844d7eed0"
osducs record version list --id "…"
osducs record headers --id "…" -a kind -a acl      # headers only, no data payload
```

Record ids are scoped to a data partition, so an id from one environment is meaningless in
another. Take them from `record search`.

## Writing records

`record add` creates or updates records of any kind from a JSON file holding one record or an
array of them. The typed nouns, such as `wellbore add`, write their own kinds; this is the way to
write anything else, reference data included.

```bash
osducs record add --file thing.json --dry-run    # what would be created and updated, and what would change
osducs record add --file thing.json
```

```
Id                           Version           Result
---------------------------  ----------------  -------
dev:reference-data--Thing:1  1777891344832579  updated
```

Writing to an id that already exists adds a new version over whatever is there. Earlier versions
stay readable with `record version get`, but on a record several teams edit, the last version is
the one everyone sees. So before writing, `record add` fetches every record the file names, and for
each that exists says which version it replaces, who changed it last and when, and what would
change:

```
dev:reference-data--Thing:1: replaces version 1777891344832578, last changed by someone@equinor.com on 2026-05-04; changes data.Configurations, adds data.Description
1 record already exists. Update it? [y/N]
```

A `removes data.…` in that list is the one to stop at: it usually means the file was copied before
someone else's change. `--yes` skips the question but still prints those lines, so a pipeline's
log shows whose version it replaced; without a terminal to ask, the command refuses rather than
guess. `--dry-run` stops before writing, whatever is in the file.

The file is checked first, and every problem is listed with its record: a missing or empty
`kind`, `acl`, `legal` or `data`, an id that is not a string, an id from another data partition,
or an id twice. A record with no id, or a `null` one, is created with an id Storage assigns.
Storage takes at most 500 records in one request, so a longer file is refused; split it. The file
is sent as it is, not rewritten.

`--skip-unchanged` leaves a record alone when it is identical to its latest version, so running
the same file again does not stack up identical versions; those are reported as `unchanged`.

## Files

`file download` saves a file's bytes, and `file upload` uploads a file and creates the record that
describes it.

### Downloading a file

```bash
osducs file download --id "dev:dataset--File.Generic:259d…"               # under the name its record gives
osducs file download --id "dev:dataset--File.Generic:259d…" --path logs/  # in another directory
```

```
Id                               Path                                           Size     Checksum
-------------------------------  ---------------------------------------------  -------  ----------------------
dev:dataset--File.Generic:259d…  /home/me/logs/no_6608!10-17_s~jan_lfptest.las  4903168  MD5 matches the record
```

The bytes are checked against the checksum in the file's record, MD5 or SHA-256, or against the
MD5 storage keeps when the record has none. A file that does not match is not saved, and a
download that fails or is interrupted leaves nothing behind under the name. An existing file is
only replaced with `--force`, and a `--path` directory that does not exist yet is created. The
name comes from the record, with anything that could lead outside the directory replaced.

### Uploading a file

```bash
osducs file upload --file log.las \
  --legal-tag dev-equinor-private-default --country NO \
  --owner data.default.owners@dev.dataservices.energy \
  --viewer data.default.viewers@dev.dataservices.energy
```

```
Id                               Name     Size     MD5
-------------------------------  -------  -------  --------------------------------
dev:dataset--File.Generic:23b9…  log.las  3000000  c86b4f7299db976566059ddc7c1bac53
```

This creates an `osdu:wks:dataset--File.Generic:1.0.0` record, filling in the file's location,
name, size and MD5 checksum; storage refuses the bytes if they arrive different from those sent.
`--name` and `--description` set the record's `data.Name` and `data.Description`.

Access and legal settings have no default, since group domains differ between environments.
They come from the options, from a record template given with `--metadata`, or from both, with the
options winning. A template copied from one of a team's existing records, without its `id`, is
the quickest way to match what it already uses, and can set any other part of the record,
including the kind. The record is checked before anything is sent, and every problem is listed
at once; `--dry-run` shows the record without uploading anything.

One upload takes at most 5.24 GB, Azure's limit for a single request; a larger file is refused.
Neither command sends the OSDU token to storage, since the signed URL authorises itself, and
neither prints that URL. `file upload-url` and `file download-url` still hand it out for other
tools.

## Wellbore bulk data

Well logs, trajectories, PPFG datasets and pressure tests carry bulk data: curves, read and written
by `<noun> data` with `welllog`, `trajectory`, `ppfg` or `pressuretest` as the noun.

```bash
osducs welllog data get --id <id> --curves MD,GR --limit 10                    # read, as JSON
osducs welllog data get --id <id> --parquet curves.parquet                     # read, to a Parquet file
osducs welllog version data --id <id> --version <version> --parquet logs/      # a version, named for the record and it
osducs welllog data add --id <id> --file curves.parquet                        # the whole bulk, as a new version
osducs welllog data add --id <id> --file part-1.parquet --file part-2.parquet  # in chunks, still one new version
osducs welllog data add --id <id> --file gamma.json --update                   # merged into the latest version
```

`--parquet` saves the data as a Parquet file, at a path or in a directory under the record's id,
instead of printing it as JSON. The options that choose rows and columns work the same;
`--describe` and `--orient` are about the JSON and cannot be combined with it. The file is
streamed to disk and put in place only once it has all arrived, and one already there is kept
unless `--force` is given. Where a curve has no value Parquet has a null; the service's JSON has
the text `"NaN"`. The file has one column more than was asked for, `__index_level_0__`, the row
number the JSON calls `index`. `data add` takes the file back as it is.

A file to write is Parquet or JSON — a data frame saved with `orient="split"` — and which one is
read from the file itself, not its name. One file replaces the bulk data. Several are sent as the
chunks of one upload session, which the service recommends past ten million values or three
thousand columns, and `--update` merges into the latest version instead of replacing it. Either
way the session is committed only once every chunk has gone; a failure or Ctrl+C abandons it, so
a half-sent upload never becomes a version.

The session's steps can also be run by hand, as the Python CLI did:

```bash
osducs welllog data session open --id <id> --mode overwrite     # prints the session id
osducs welllog data session send --id <id> --session <session> --file part-1.parquet
osducs welllog data session update --id <id> --session <session> --state commit
osducs welllog data session list --id <id>
```

`welllog version update-stats` recomputes a version's curve statistics from its bulk data.
`--debug` leaves request and response bodies out for `data add`, `session send` and `--parquet`:
logging one would mean reading the whole file into memory first.

## Operations

These commands look after the index, replay and purge records, and see the whole data partition.
Most need operator roles, such as `service.search.admin`, `users.datalake.ops` or
`service.storage.admin`; `index gaps --ids-from` and `index status` need only the viewer roles.
Each command's `--help` says which under *Requires*, and the command reference lists
[every command that needs an operator role](COMMANDS.md#commands-that-need-an-operator-role).

### Re-indexing, replaying and purging

The `index` commands re-index from Storage, and delete a kind's index; `record replay` sends
records from Storage to what consumes them again, and `record purge` deletes for good.

```bash
osducs index reindex --kind "osdu:wks:master-data--Well:1.0.0"                # re-index a kind in place
osducs index reindex --kind "osdu:wks:master-data--Well:1.0.0" --force-clean  # delete its index first, for a changed mapping
osducs index reindex-records --id "dev:master-data--Well:1000,dev:master-data--Well:1001"
osducs index delete --kind "osdu:wks:master-data--Well:1.0.0"
osducs index reindex-partition                                                 # every kind in the data partition
osducs record replay --operation reindex --kind "osdu:wks:master-data--Well:1.0.0"
osducs record replay-status --id f506be08-b51f-4cdd-a9ee-d9454ad51600         # -o json for each kind
osducs record purge --id "dev:master-data--Well:1000"                         # the record and every version, for good
osducs record version purge --id "dev:master-data--Well:1000" --limit 5       # versions, keeping the latest
```

`record replay` takes `--operation reindex`, which sends the records to the Indexer, or `replay`,
which publishes them as record changes to every consumer. It prints a replay id to follow with
`record replay-status`.

### Listing every group

`group list` lists the groups you are a member of; `group list --all` lists every group in the
data partition, and `--type` narrows it.

```bash
osducs group list --all                                                        # every group in the data partition
osducs group list --all --type data                                            # data groups only; also user, service
```

### Commands that ask first

A command that deletes, or reaches across the whole data partition, says what it is about to do
and where, and asks:

```
Delete the search index of osdu:wks:master-data--Well:1.0.0. Its records stay in Storage, but searches for the kind find nothing until it is re-indexed.
Data partition dev on https://<instance>.energy.azure.com.
Go ahead? [y/N]
```

`--yes` skips the question but not the two lines above it, so a script's log still says what it
did and where. Without a terminal to ask at, and without `--yes`, the command refuses rather
than guess. `index reindex` asks only with `--force-clean`: re-indexing a kind in place is
routine, deleting its index first is not. `record replay` asks only without `--kind`, for the
same reason. Every `delete` asks as well, `record delete` and `group member delete` included.

### Finding records Search has not indexed

Search only finds records that reached the index. A record whose indexing failed before it
was written, or whose change event was lost, is simply absent, and nothing reports it.
`index gaps` compares the ids a kind has in Storage with those in Search, or, for those without
an admin role, checks a list of records you give it; see
[Checking a list of records](#checking-a-list-of-records).

```bash
osducs index gaps --kind "osdu:wks:work-product-component--WellLog:1.4.0"            # what differs
osducs index gaps --kind "osdu:wks:work-product-component--WellLog:1.4.0" --reindex  # and re-index what Search lacks
osducs index gaps --kind "osdu:wks:work-product-component--WellLog:1.4.0" -o json    # counts and gaps, for a script
```

```
Storage has 4,812, Search has 4,810. 2 not in Search, 0 not in Storage. Records written in the last few minutes may still be indexing; --reindex re-indexes the missing ones.
Id                          Gap
--------------------------  -------------
dev:master-data--Well:1000  not in search
dev:master-data--Well:1001  not in search
```

*Not in search* is a record the Indexer never indexed; `--reindex` asks it to, after saying how
many and asking first. *Not in storage* is one deleted or made inactive in Storage that is still
in the index, for instance when its delete event was lost; `--reindex` sends these too, and the
Indexer, not finding them in Storage, removes them from the index. Every difference is looked up
again in Search before it is reported, so a record indexed or deleted while the command ran is
left out.

Storage's list of a kind ignores record ACLs, and Search does not, so a record Search lacks is
fetched from Storage before it is reported. One whose ACL leaves you out is *no access*, not
a gap, and `--reindex` leaves it alone. A record in the index but missing from Storage's list is
fetched too: *other kind in storage* is one written again under a newer kind, whose old entry
is left in this kind's index. `-o json` gives the counts beside the gaps.

The kind must be exact, since Storage lists records only by exact kind; run it once per
version. Listing a kind needs `service.storage.admin`, since Storage's list ignores record ACLs,
and `--reindex` needs `service.search.admin`.

#### Checking a list of records

Without `service.storage.admin`, check the records you know about instead: the ids a loader
wrote, in a file with one per line, or as a JSON array of ids or of records with an `id`. `-`
reads them from stdin. This needs only the viewer roles:

```bash
osducs index gaps --ids-from loaded-welllogs.txt
osducs index gaps --ids-from loaded-welllogs.json -o json
```

Each id is looked up in Search, and only those Search lacks are fetched from Storage. Besides
*not in search*, a listed record can be *not in storage*, never written or since deleted, or
*no access*: Storage has it, but its ACL does not include your groups, so neither service shows
it to you. The ids can be of any kind and version; Search is asked per entity type.

Records that were indexed with a warning, such as a failed CRS conversion, are in Search and not
a gap; [`index status`](#counting-records-indexed-with-a-problem) counts them.

### Counting records indexed with a problem

The Indexer writes an `index` block on each record it indexes, with a `statusCode` and a
`trace`. 200 is a clean index. 400 is a warning: the record is in the index, but part of it
could not be indexed, such as a CRS conversion that failed. 404 is *schema not found*: the
record is indexed without its schema, so only its metadata can be searched, not its `data`.
`index status` counts these per kind:

```bash
osducs index status                                                   # every kind
osducs index status --kind "*:*:work-product-component--WellLog:*"    # the WellLog versions
osducs index status --kind "*:*:work-product-component--WellLog:*" -o json
```

```
16 with warnings (400) in 2 kind(s), 0 without a schema (404), 0 with another code. Only records you can read are counted. See why with: osducs record search -k osdu:wks:work-product-component--WellLog:1.2.0 -q "index.statusCode:400" --returned-fields id,index
Kind                                            Warnings (400)  No schema (404)  Other  Total
----------------------------------------------  --------------  ---------------  -----  -----
osdu:wks:work-product-component--WellLog:1.2.0  15              0                0      15
osdu:wks:work-product-component--WellLog:1.3.0  1               0                0      1
```

*Other* is any code that is neither 200, 400 nor 404. The summary ends with the search that
lists the records behind the top row, with their traces. `-o json` gives the totals beside the
kinds.

It is one Search aggregation by kind per column, so it needs only the viewer roles, and counts
only the records you can read. Search answers at most 1,000 kinds per aggregation; if it reaches
that, the summary says so, a count Search may have cut is left blank (`null` in JSON) rather
than shown as 0, and `--kind` narrows it. The totals in the summary and in `-o json` are Search's
count of every matching record, so they hold even then. Records that never reached the
index have no `index` block and are not counted;
[`index gaps`](#finding-records-search-has-not-indexed) finds those.

## Notification subscriptions

Notification subscriptions are kept by Register. A subscription sends a topic's messages to a push
endpoint, with a secret the endpoint checks them by; its file holds `name`, `topic`,
`pushEndpoint` and the `secret`, which is why it is read from a file rather than options.

```bash
osducs topic list                                                   # what can be subscribed to
osducs subscription add --file subscription.json                    # prints the id and notification id
osducs subscription get --id <id>
osducs subscription update-secret --id <id> --file secret.json
osducs subscription delete --id <id>
```

ADME has no way to list every subscription: `subscription find --notification-id` looks them up
by the notification id a subscription is created with.

The subscription and secret files are sent as they are written, and `--debug` leaves the bodies
of `subscription add`, `update-secret` and `find` out of its log, since they carry the secret.

## Shell completion

```bash
echo 'eval "$(osducs completion zsh)"' >> ~/.zshrc
```

`bash`, `fish` and `powershell` are also supported; each script carries its own install line.
Completion covers nouns, verbs and enum values, and needs no network or token — Tab never
authenticates.

## When something looks wrong

`--debug` prints the request and response, which is usually enough to tell a CLI problem from
a service one:

```bash
osducs record get --id "…" --debug
```

See [TROUBLESHOOTING.md](TROUBLESHOOTING.md) for the failure modes we have actually hit.
