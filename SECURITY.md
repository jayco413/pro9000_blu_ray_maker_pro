# Security Policy

## Supported versions

Blu Ray Maker Pro 9000 is early software. Security fixes go into the latest release only.

| Version | Supported |
|---|---|
| 0.1.x (latest) | Yes |
| Older | No |

## Reporting a vulnerability

Please **do not** open a public issue for a security problem.

Report it privately through GitHub's vulnerability reporting: open the repository's **Security** tab and choose
**Report a vulnerability** (GitHub Security Advisories). Include:

- the affected version and operating system;
- what the problem is and what an attacker could do with it;
- steps or a proof of concept to reproduce it.

You should get an acknowledgement within a week. We will keep you informed while we work on a fix, agree on a
disclosure date with you, and credit you in the advisory unless you prefer not to be named.

## Scope

Examples of what we want to hear about:

- database credentials or connection strings leaking into logs, exports or error messages;
- ways to make the tool write to, move or delete files under a configured read-only media root;
- bypasses of the production-database write guard;
- crafted project exports, disc plans or media files that cause code execution, or command injection through
  external tool invocation.

Problems in third-party tools the project calls (FFmpeg, tsMuxeR, libbluray, PostgreSQL) should be reported to those
projects; tell us too if Blu Ray Maker Pro 9000 makes them exploitable.
