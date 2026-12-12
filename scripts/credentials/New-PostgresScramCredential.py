# Generates a random password and its PostgreSQL SCRAM-SHA-256 verifier. Writes both to files; prints nothing secret.
import base64, hashlib, hmac, os, secrets, sys
out = sys.argv[1]
pw = secrets.token_urlsafe(32)
salt = os.urandom(16); it = 4096
salted = hashlib.pbkdf2_hmac('sha256', pw.encode(), salt, it)
ck = hmac.new(salted, b'Client Key', 'sha256').digest()
sk = hmac.new(salted, b'Server Key', 'sha256').digest()
stored = hashlib.sha256(ck).digest()
verifier = f"SCRAM-SHA-256${it}:{base64.b64encode(salt).decode()}${base64.b64encode(stored).decode()}:{base64.b64encode(sk).decode()}"
open(out + '.pw', 'w').write(pw)
open(out + '.scram', 'w').write(verifier)
print('generated', len(pw), 'chars')
