#!/usr/bin/env python3
"""Construit le Discord de Melchisedec, d'après plan.py et textes.py. À relancer autant qu'on veut : ce qui existe est retouché, rien n'est créé en double, rien n'est effacé.

  python3 construire.py essai            à blanc, sans toucher au serveur : tout est vérifié contre les limites de Discord
  python3 construire.py construire       pour de vrai
  python3 construire.py construire salons,messages    seulement ces étapes (roles, emojis, autocollants, sons, salons, messages, invitations, filtres, reglages, questions)
  python3 construire.py tables           écrit le fichier à donner au bot des tables (commande /import d'Auto Voice Channels)
  python3 construire.py verifier         relit le vrai serveur et calcule ce que voit chaque sorte de membre
  python3 construire.py annoncer texte.md [image] [news|playtests|soirees]
                                         Salem publie ce texte dans #announcements ; avec un rôle, il réveille ceux qui l'ont choisi (seulement si Loïc l'a demandé)
  python3 construire.py coulisse         Salem publie le prochain sneak-peek de la réserve (reserve.py) ; un par jour, il refuse le deuxième
  python3 construire.py coulisse liste   ce qui est parti, ce qui vient et quand
  python3 construire.py coulisse <nom>   celui-là, tout de suite ; s'il est déjà parti, son texte est remis d'après reserve.py

Les images viennent de /mnt/project-files/discord/images (visuels.js) ; les numéros des salons, rôles et messages sont gardés dans etat.json, à côté.
La clé de Salem n'est écrite nulle part : le nuage l'ajoute lui-même aux demandes envoyées à discord.com (secret réseau de l'environnement « Default »).
"""
import base64, hashlib, io, json, mimetypes, os, re, sys, time
from datetime import datetime
from urllib.parse import quote, unquote
from zoneinfo import ZoneInfo
import plan as P, reserve as R, textes as T

SERVEUR, PROPRIETAIRE, DISCORD, API = '1586137540077813770', '1586135473359822889', '1008776202191634432', 'https://discord.com/api/v10'
DOSSIER = os.environ.get('DISCORD_DOSSIER', '/mnt/project-files/discord')
CAPTURES = os.environ.get('DISCORD_CAPTURES', '/mnt/project-files/steam/captures')
IMAGES, GIFS, ETAT = os.path.join(DOSSIER, 'images'), os.path.join(DOSSIER, 'gifs'), os.path.join(DOSSIER, 'etat.json')
BLOCS = 1 << 15   # un message « à blocs » (Components V2)
PARIS = ZoneInfo('Europe/Paris')


# ================================================================ parler à Discord, pour de vrai ou à blanc
class Discord:
    def __init__(self):
        import requests
        self.s = requests.Session(); self.s.headers['User-Agent'] = 'DiscordBot (https://github.com/discord/discord-api-docs, 1.0)'; self.appels = 0

    def __call__(self, verbe, route, corps=None, fichiers=None, tolere=False):
        for essai in range(8):
            if fichiers:
                formulaire = {'payload_json': (None, json.dumps(corps), 'application/json')} if 'name' not in (corps or {}) or 'message' in corps else {k: (None, str(v)) for k, v in corps.items()}
                for i, (nom, octets) in enumerate(fichiers):
                    formulaire['file' if 'payload_json' not in formulaire else f'files[{i}]'] = (nom, octets, mimetypes.guess_type(nom)[0] or 'application/octet-stream')
                r = self.s.request(verbe, API + route, files=formulaire, timeout=60)
            else:
                r = self.s.request(verbe, API + route, json=corps, timeout=30)
            self.appels += 1
            if r.status_code == 429:
                attente = float(r.json().get('retry_after', 1)) + 0.2; print(f'   (Discord demande d’attendre {attente:.1f} s)', flush=True); time.sleep(attente); continue
            if r.status_code >= 500: time.sleep(1.5 * (essai + 1)); continue
            if r.status_code >= 400:
                if tolere: return {'erreur': r.status_code, 'detail': r.text[:900]}
                raise SystemExit(f'{verbe} {route} : {r.status_code}\n{r.text[:1500]}')
            if float(r.headers.get('X-RateLimit-Remaining', 1)) == 0: time.sleep(min(float(r.headers.get('X-RateLimit-Reset-After', 0)), 15))
            return r.json() if r.content else {}
        raise SystemExit(f'{verbe} {route} : Discord ne répond pas')


class ABlanc:
    """Un faux Discord : il range ce qu'on lui envoie et refuse ce que le vrai refuserait."""
    def __init__(self):
        self.n, self.appels, self.roles, self.fils, self.emojis, self.regles = 9000, 0, {}, 0, [], []; self.colles, self.sons = [], []; self.salem = dict(id='1', name='Salem', managed=True, position=1)
        self.salons = {i: dict(id=i, type=t, name=n) for i, t, n in (('1586137540795310260', 4, 'Text Channels'), ('1586137540795310261', 4, 'Voice Channels'), ('1586137540795310262', 0, 'general'), ('1586137540795310263', 2, 'General'))}
        self.communaute, self.bot, self.arrivee = False, [], {}

    def _id(self): self.n += 1; return str(self.n)

    def __call__(self, verbe, route, corps=None, fichiers=None, tolere=False):
        self.appels += 1; c = dict(corps) if isinstance(corps, dict) else {}; assert len(json.dumps(c)) < 12_000_000
        for nom, octets in fichiers or []: assert 0 < len(octets) < 10 * 1024 * 1024, (nom, len(octets))
        if verbe == 'GET':
            if route.endswith('/channels'): return list(self.salons.values())
            if route.endswith('/roles'): return [dict(id=SERVEUR, name='@everyone', permissions='0', position=0), self.salem, *self.bot, *self.roles.values()]
            if route.endswith('/emojis'): return self.emojis
            if route.endswith('/stickers'): return self.colles
            if route.endswith('/soundboard-sounds'): return dict(items=self.sons)
            if route.endswith('/rules'): return self.regles
            if route.endswith('/onboarding'): return self.arrivee
            return dict(id=SERVEUR, features=['COMMUNITY'] if self.communaute else [])
        if route.endswith('/channels') and verbe == 'POST' or (route.startswith('/channels/') and route.count('/') == 2 and verbe == 'PATCH'):
            i = self._id() if verbe == 'POST' else route.split('/')[2]; o = {**self.salons.get(i, {}), **c, 'id': i}; verifier_salon({**c, 'type': o.get('type')}, self.communaute)
            for t in o.get('available_tags') or []: t.setdefault('id', self._id())
            self.salons[i] = o; return o
        if route.startswith('/guilds') and '/roles/' in route and verbe == 'PATCH' and route.split('/')[-1] in self.roles: self.roles[route.split('/')[-1]].update(c); return c
        if route.endswith('/roles') and verbe == 'PATCH': assert any(x['id'] == '1' for x in corps); [{**self.roles, '1': self.salem}[x['id']].update(position=x['position']) for x in corps]; return []
        if route.endswith('/roles') and verbe == 'POST': assert 0 < len(c['name']) <= 100; i = self._id(); self.roles[i] = {**c, 'id': i, 'position': 1}; return self.roles[i]
        if '/pins/' in route: return {}
        if '/reactions/' in route: e = unquote(route.split('/')[-2]); assert verbe == 'PUT' and (e.split(':')[-1] in {x['id'] for x in self.emojis} if ':' in e else not e.isascii()), e; return {}
        if '/messages' in route or route.endswith('/threads'):
            m = c.get('message', c); verifier_message(m, fichiers); i = self._id()
            if 'message' in c: assert 1 <= len(c['name']) <= 100 and len(c.get('applied_tags', [])) <= 5; self.fils += 1; self.salons[i] = dict(id=i, type=11, name=c['name'])
            return dict(id=i, channel_id=route.split('/')[2], message=dict(id=i))
        if route.endswith('/onboarding'): verifier_questions(c, self.salons); self.arrivee = c; return c
        if route.endswith('/auto-moderation/rules') and verbe == 'POST': verifier_filtre(c); self.regles.append({**c, 'id': self._id()}); return self.regles[-1]
        if route.endswith('/stickers'): assert 2 <= len(c['name']) <= 30 and 2 <= len(c['description']) <= 100 and len(fichiers[0][1]) < 512 * 1024; self.colles.append(c); return c
        if route.endswith('/soundboard-sounds'): assert 2 <= len(c['name']) <= 32 and len(c['sound']) < 512 * 1024 * 4 / 3; self.sons.append(c); return c
        if route.endswith('/invites'): return dict(code='ESSAI' + self._id())
        if route == f'/guilds/{SERVEUR}' and 'features' in c: assert c['rules_channel_id'] in self.salons and c['public_updates_channel_id'] in self.salons; self.communaute = True
        if route.endswith('/emojis') and verbe == 'POST': assert 2 <= len(c['name']) <= 32 and len(c['image']) < 256 * 1024 * 4 / 3; self.emojis.append(dict(id=self._id(), name=c['name'])); return self.emojis[-1]
        return {**c, 'id': self._id()}


def verifier_salon(c, communaute):
    if 'name' in c: assert 1 <= len(c['name']) <= 100, c['name']
    t = c.get('type'); assert len(c.get('topic') or '') <= (4096 if t == P.FORUM else 1024), (c.get('name'), len(c['topic']))
    assert t not in (P.FORUM, P.ANNONCES) or communaute, 'forum ou annonces avant le mode Communauté'
    e = c.get('available_tags') or []; assert len(e) <= 20 and all(1 <= len(x['name']) <= 20 for x in e), [x['name'] for x in e if len(x['name']) > 20]


def _parcourt(blocs):
    for b in blocs:
        yield b; yield from _parcourt(b.get('components', []))


def verifier_message(m, fichiers):
    assert m.get('allowed_mentions') == {'parse': []}, 'un message de Salem ne doit réveiller personne'
    assert len(fichiers or []) <= 10 and all(len(o) <= 10 * 1024 * 1024 for _, o in fichiers or []), 'dix images au plus, de 10 Mo au plus chacune'
    if m.get('flags', 0) & BLOCS:
        assert 'content' not in m; tous = list(_parcourt(m['components'])); textes = [b['content'] for b in tous if b['type'] == 10]
        assert len(tous) <= 40 and sum(map(len, textes)) <= 4000, (len(tous), sum(map(len, textes)))
        joints = {b['items'][0]['media']['url'] for b in tous if b['type'] == 12}; assert joints == {'attachment://' + n for n, _ in fichiers or []}, joints
        for b in tous:
            if b['type'] == 1: assert 1 <= len(b['components']) <= 5
            if b['type'] == 2: assert b['style'] == 5 and b['url'].startswith('https://') and len(b['label']) <= 80
    else: assert 0 < len(m.get('content', '')) <= 2000, len(m.get('content', ''))
    assert '{' not in json.dumps(m, ensure_ascii=False).replace('{"', '').replace('": {', '').replace('[{', '').replace(', {', '').replace('{}', ''), 'un nom de salon n’a pas été remplacé'


def verifier_questions(c, salons):
    assert len(c['default_channel_ids']) >= 7 and all(i in salons for i in c['default_channel_ids'])
    for q in c['prompts']:
        assert 1 <= len(q['title']) <= 100
        for o in q['options']: assert 1 <= len(o['title']) <= 50 and len(o['description']) <= 100 and (o['role_ids'] or o['channel_ids']), o


def verifier_filtre(c):
    d = c['trigger_metadata']; assert all(len(m) <= 60 for m in d.get('keyword_filter', []) + d.get('allow_list', [])) and all(len(a['metadata'].get('custom_message', '')) <= 150 for a in c['actions'])


# ================================================================ les pièces des messages
def texte(t): return dict(type=10, content=t)
def image(nom, legende): return dict(type=12, items=[dict(media=dict(url='attachment://' + nom), description=legende)])
def trait(): return dict(type=14, divider=True, spacing=1)
def boite(*b, couleur=0xc2412b): return dict(type=17, accent_color=couleur, components=[x for x in b if x])
def rangee(*b): return dict(type=1, components=list(b))
def bouton(nom, adresse, emoji=None): return dict(type=2, style=5, label=nom, url=adresse, **(dict(emoji=dict(name=emoji)) if emoji else {}))
def blocs(*b): return dict(flags=BLOCS, components=list(b), allowed_mentions={'parse': []})
def simple(t): return dict(content=t, allowed_mentions={'parse': []})
def lire(*chemin):
    with open(os.path.join(*chemin), 'rb') as f: return f.read()
def donnee(nom): return 'data:image/png;base64,' + base64.b64encode(lire(IMAGES, nom)).decode()


class Chantier:
    def __init__(self, d, a_blanc):
        self.d, self.a_blanc, self.g = d, a_blanc, f'/guilds/{SERVEUR}'
        self.e = json.load(open(ETAT, encoding='utf8')) if os.path.exists(ETAT) and not a_blanc else {}
        for k in ('roles', 'salons', 'etiquettes', 'messages', 'emojis', 'filtres', 'invitations', 'empreintes'): self.e.setdefault(k, {})

    def garder(self):
        if self.a_blanc: return
        with open(ETAT + '.tmp', 'w', encoding='utf8') as f: json.dump(self.e, f, ensure_ascii=False, indent=1)
        os.replace(ETAT + '.tmp', ETAT)

    def neuf(self, cle, contenu):   # vrai si ce contenu n'a pas encore été envoyé tel quel
        h = hashlib.sha1(contenu if isinstance(contenu, bytes) else json.dumps(contenu, sort_keys=True).encode()).hexdigest()[:16]
        if self.e['empreintes'].get(cle) == h: return False
        self.e['empreintes'][cle] = h; return True

    # -------------------------------------------------- rôles
    def roles(self):
        la = {r['id']: r for r in self.d('GET', self.g + '/roles')}
        self.d('PATCH', f'{self.g}/roles/{SERVEUR}', dict(permissions=str(P.MEMBRE)))
        for r in P.ROLES:
            c = dict(name=r['nom'], permissions=str(r.get('droits', 0)), colors=dict(primary_color=r.get('couleur', 0), secondary_color=None, tertiary_color=None), hoist=r.get('a_part', False), mentionable=r.get('appelable', False))
            i = self.e['roles'].get(r['cle'])
            if i in la:
                if self.neuf('role_' + r['cle'], c): self.d('PATCH', f'{self.g}/roles/{i}', c)
            else: self.e['roles'][r['cle']] = self.d('POST', self.g + '/roles', c)['id']; self.neuf('role_' + r['cle'], c); self.garder()
        n, voulu, la = len(P.ROLES), {self.e['roles'][r['cle']]: len(P.ROLES) - k for k, r in enumerate(P.ROLES)}, self.d('GET', self.g + '/roles')
        voulu[next(r['id'] for r in la if r.get('managed') and r['name'] == 'Salem')] = n + 1   # Salem doit rester au-dessus de ce qu'il range, et se compter dans la liste
        if any(r['position'] != voulu.get(r['id'], r['position']) for r in la): self.d('PATCH', self.g + '/roles', [dict(id=i, position=p) for i, p in voulu.items()])
        print(f'rôles : {n}')

    def _droits(self, o, attend=False):
        o, bot = dict(o or {}), 'tables' in self.e['roles']
        if not bot:
            o.pop('tables', None)
            if attend: o.pop(P.TOUS, None)
        elif 'tables' not in o and not o.get(P.TOUS, (0, 0))[1] & P.VOIR: o['tables'] = (0, P.VOIR)
        role = lambda r: SERVEUR if r == P.TOUS else self.e['roles'][r]
        return [dict(id=role(r), type=0, allow=str(a), deny=str(b)) for r, (a, b) in o.items()]

    # -------------------------------------------------- salons
    def _salon(self, s, parent=None, herite=None):
        c = dict(name=s['nom'], permission_overwrites=self._droits(s.get('droits', herite), s.get('attend')))
        if s.get('type', P.CATEGORIE) != P.CATEGORIE: c['parent_id'] = parent
        if 'sujet' in s: c['topic'] = s['sujet']
        if s.get('type') == P.VOCAL: c.update(user_limit=s.get('places', 0), bitrate=64000)
        if s.get('type') == P.FORUM:
            anciens = {t['name']: t for t in self.e['etiquettes'].get(s['cle'], [])}
            c.update(available_tags=[{**({'id': anciens[n]['id']} if n in anciens else {}), 'name': n, 'emoji_name': e, 'moderated': m} for n, e, m in s['etiquettes']], default_sort_order=s['tri'],
                     default_forum_layout=1, default_auto_archive_duration=s['archive'], flags=16 if s.get('etiquette_obligatoire') else 0, default_reaction_emoji=dict(emoji_name=s['reaction'], emoji_id=None))
        i, cle = self.e['salons'].get(s['cle']) or s.get('adopte'), 'salon_' + s['cle']
        if i in self.la:
            if self.neuf(cle, c): o = self.d('PATCH', f'/channels/{i}', c)
            else: o = None
        else:
            o = self.d('POST', self.g + '/channels', dict(c, type=s.get('type', P.CATEGORIE))); i = o['id']; self.la.add(i); self.neuf(cle, c)
            if c.get('flags') and not o.get('flags', 0) & c['flags']: self.d('PATCH', f'/channels/{i}', dict(flags=c['flags']))   # « étiquette obligatoire » ne se règle qu'après
        self.e['salons'][s['cle']] = i
        if o and s.get('type') == P.FORUM: self.e['etiquettes'][s['cle']] = [dict(id=t['id'], name=t['name']) for t in o['available_tags']]
        self.garder(); return i

    def salons(self):
        self.la = {c['id'] for c in self.d('GET', self.g + '/channels')}
        self.e['roles'].pop('tables', None); self.e['roles'].update({'tables': r['id'] for r in self.d('GET', self.g + '/roles') if (r.get('tags') or {}).get('bot_id') == P.BOT_TABLES})
        ordre = {c['cle']: c for c in P.PLAN}
        # d'abord les règles et le journal : Discord les veut pour ouvrir le mode Communauté, qui donne les forums et les annonces
        for cat, cle in (('maison', 'regles'), ('bureau', 'journal')):
            p = self._salon(ordre[cat]); self._salon(next(s for s in ordre[cat]['salons'] if s['cle'] == cle), p, ordre[cat].get('droits'))
        if 'COMMUNITY' not in self.d('GET', self.g)['features']:
            self.d('PATCH', self.g, dict(features=['COMMUNITY'], rules_channel_id=self.e['salons']['regles'], public_updates_channel_id=self.e['salons']['journal'], verification_level=2, explicit_content_filter=2,
                                         default_message_notifications=1, preferred_locale='fr')); print('mode Communauté : ouvert')
        n = 0
        for cat in P.PLAN:
            avant = self.e['empreintes'].get('salon_' + cat['cle']); p = self._salon(cat); n += 1
            if self.e['empreintes']['salon_' + cat['cle']] != avant:   # changer les droits d'une rubrique change aussi ceux des salons qui avaient les mêmes : on les renvoie tous
                for s in cat['salons']: self.e['empreintes'].pop('salon_' + s['cle'], None)
            for s in cat['salons']: self._salon(s, p, cat.get('droits')); n += 1
        places = []
        for k, cat in enumerate(P.PLAN):   # de seize en seize : le bot des tables glisse les siennes entre deux salons sans avoir à tout ranger
            places.append(dict(id=self.e['salons'][cat['cle']], position=k))
            for rang, s in enumerate(cat['salons'], 1): places.append(dict(id=self.e['salons'][s['cle']], position=16 * rang))
        self.d('PATCH', self.g + '/channels', places); print(f'salons et rubriques : {n}', '(le bot des tables est là)' if 'tables' in self.e['roles'] else '(le bot des tables n’est pas encore là)')

    # -------------------------------------------------- emojis
    def emojis(self):
        la = {e['name']: e['id'] for e in self.d('GET', self.g + '/emojis')}
        for f in sorted(os.listdir(os.path.join(IMAGES, 'emoji'))):
            n = f[:-4]
            if n not in la: la[n] = self.d('POST', self.g + '/emojis', dict(name=n, image=donnee('emoji/' + f), roles=[]))['id']
        self.e['emojis'] = la; self.garder(); print(f'emojis : {len(la)}')

    def autocollants(self):
        la = {x['name'] for x in self.d('GET', self.g + '/stickers')}
        for f, nom, desc, mots in P.AUTOCOLLANTS:
            if nom not in la: self.d('POST', self.g + '/stickers', dict(name=nom, description=desc, tags=mots), [(f + '.png', lire(IMAGES, 'autocollants', f + '.png'))])
        print(f'autocollants : {len(P.AUTOCOLLANTS)}')

    def sons(self):
        la = {x['name'] for x in self.d('GET', self.g + '/soundboard-sounds')['items']}
        for f, nom, emoji in P.SONS:
            if nom not in la: self.d('POST', self.g + '/soundboard-sounds', dict(name=nom, sound='data:audio/ogg;base64,' + base64.b64encode(lire(DOSSIER, 'sons', f + '.ogg')).decode(), volume=0.7, emoji_name=emoji))
        print(f'sons : {len(P.SONS)}')

    # -------------------------------------------------- messages
    def _noms(self, l=None):
        m = {k: f'<#{v}>' for k, v in self.e['salons'].items()}; m.update({k: f'<@&{v}>' for k, v in self.e['roles'].items() if k in ('mod', 'news', 'playtests', 'soirees')})
        if l: m.update({k: m[f'{k}_{l}'] for k in ('lfg', 'chat', 'salon', 't1', 't2', 't3', 't4', 'creer')})
        return m

    def _dire(self, t, noms): return re.sub(r'\[\[(.*?)\]\]', r'\1' if 'tables' in self.e['roles'] else '', t, flags=re.S).format(**noms)

    def poster(self, cle, salon, m, fichiers=()):
        envoi, i, vus = [(f[0], lire(*f[1])) for f in fichiers], self.e['messages'].get(cle), [dict(description=f[2]) if len(f) > 2 else {} for f in fichiers]
        change = self.neuf('msg_' + cle, dict(m, _f=[[n, hashlib.sha1(o).hexdigest()] for n, o in envoi]))
        if i and not change: return i
        corps = dict(m, attachments=[dict(id=k, filename=n, **vus[k]) for k, (n, _) in enumerate(envoi)]) if envoi else m
        if i: self.d('PATCH', f"/channels/{self.e['salons'][salon]}/messages/{i}", corps, envoi or None)
        else: i = self.d('POST', f"/channels/{self.e['salons'][salon]}/messages", corps, envoi or None)['id']
        self.e['messages'][cle] = i; self.garder(); return i

    def epingler(self, salon, i):
        if self.neuf('epingle_' + i, i): self.d('PUT', f"/channels/{self.e['salons'][salon]}/messages/pins/{i}"); self.garder()

    def afficher(self, cle, forum, titre, contenu, etiquette, fichiers=()):   # un post de forum, épinglé en haut et fermé aux réponses
        m, envoi, fil = simple(contenu), [(n, lire(*c)) for n, c in fichiers], self.e['messages'].get(cle)
        if envoi: m['attachments'] = [dict(id=k, filename=n) for k, (n, _) in enumerate(envoi)]
        change = self.neuf('post_' + cle, [titre, m])
        if fil and not change: return
        tag = [t['id'] for t in self.e['etiquettes'][forum] if t['name'] == etiquette]; assert tag, etiquette
        if fil: self.d('PATCH', f'/channels/{fil}/messages/{fil}', m, envoi or None); self.d('PATCH', f'/channels/{fil}', dict(name=titre))
        else:
            fil = self.d('POST', f"/channels/{self.e['salons'][forum]}/threads", dict(name=titre, auto_archive_duration=10080, applied_tags=tag, message=m), envoi or None)['id']
            self.e['messages'][cle] = fil; self.garder(); self.d('PATCH', f'/channels/{fil}', dict(flags=2, locked=True))
        self.garder()

    def messages(self):
        n = self._noms(); f = lambda t, l=None: self._dire(t, self._noms(l) if l else n)
        # la page d'accueil
        self.poster('accueil', 'accueil', blocs(boite(image('accueil.jpg', 'Melchisedec: four beasts, a ladder, and an eye in the sky.'), texte(f(T.ACCUEIL_1)), trait(), texte(f(T.ACCUEIL_2)), trait(), texte(f(T.ACCUEIL_3)), trait(),
                                                      texte(f(T.ACCUEIL_4)), rangee(*[bouton(*x) for x in T.LIENS]) if T.LIENS else None, texte(f(T.ACCUEIL_5)))), [('accueil.jpg', (IMAGES, 'accueil-1600x900.jpg'))])
        # les règles, une page par langue, puis le sommaire en bas (c'est là que Discord ouvre le salon)
        pages = {l: self.poster('regles_' + l, 'regles', blocs(boite(texte(f(T.REGLES[l])), couleur=0x2b4f8f))) for l in T.LANGUES}
        b = [bouton(T.COINS[l]['nom'], f"https://discord.com/channels/{SERVEUR}/{self.e['salons']['regles']}/{pages[l]}", T.COINS[l]['drapeau']) for l in T.LANGUES]
        self.poster('regles_index', 'regles', blocs(boite(texte(T.REGLES_INDEX), rangee(*b[:4]), rangee(*b[4:]), texte(T.REGLES_PIED))))
        # les nouvelles
        self.poster('annonce', 'annonces', simple(T.ANNONCE)); self.poster('notes', 'notes', simple(T.NOTES))
        for k, (tas, t) in enumerate(T.COULISSES): self.poster(f'coulisses_{k}', 'coulisses', simple(t), [('melchisedec-' + n.replace('_', '-'), (GIFS if n.endswith('.gif') else CAPTURES, n), vu) for n, vu in tas])
        # chaque coin : l'accueil avec sa bannière, et le mode d'emploi des tables, épinglé dans le forum
        for l in T.LANGUES:
            c = T.COINS[l]
            self.poster('accueil_' + l, 'accueil_' + l, blocs(boite(image(f'melchisedec-{l}.jpg', c['nom']), texte(f(c['bloc1'], l)), trait(), texte(f(c['bloc2'], l)), trait(), texte(f(c['autres'], l)), trait(), texte(f(c['bloc3'], l)), texte(f(c['bloc4'], l)),
                                                                    couleur=0xe0ac35)), [(f'melchisedec-{l}.jpg', (IMAGES, f'banniere-{l}-1600x560.jpg'))])
            self.afficher('lfg_' + l, 'lfg_' + l, c['lfg_titre'], f(c['lfg_texte'], l), c['etiquettes'][5], [('quatre-paires-d-yeux.png', (IMAGES, 'salem-banniere-1360x480.png'))])
        # les salons communs
        for cle, t in (('bonjour', T.BONJOUR), ('strategie', T.STRATEGIE), ('theories', T.THEORIES), ('creations', T.CREATIONS), ('divers', T.DIVERS), ('aide', T.AIDE), ('beta_versions', T.BETA_VERSIONS)): self.poster('mot_' + cle, cle, simple(t))
        self.afficher('bugs', 'bugs', T.BUGS_TITRE, T.BUGS, 'translation'); self.afficher('idees', 'idees', T.IDEES_TITRE, T.IDEES, 'languages'); self.afficher('beta_avis', 'beta_avis', 'À lire d’abord · Read me first', T.BETA_AVIS, T.BETA_ETIQUETTES[2][0])
        print(f"messages : {len(self.e['messages'])}")

    # -------------------------------------------------- un sneak-peek par jour
    def partis(self):   # ceux de la réserve déjà publiés, et quand : l'heure d'un message se lit dans son numéro
        return {k[8:]: datetime.fromtimestamp(((int(i) >> 22) + 1420070400000) / 1000, PARIS) for k, i in self.e['messages'].items() if k.startswith('reserve_')}

    def coulisse(self, p):
        i = self.poster('reserve_' + p['nom'], 'coulisses', simple(R.texte(p)), [(R.fichier(p), (GIFS, 'coulisses', p['nom'] + '.gif'), p['vu'])]); em = self.e['emojis']
        for v in p.get('votes', ()): self.d('PUT', f"/channels/{self.e['salons']['coulisses']}/messages/{i}/reactions/{quote(v + ':' + em[v] if v in em else v)}/@me")
        return i

    # -------------------------------------------------- l'arrivée d'un nouveau
    def questions(self):
        s, r, em, n = self.e['salons'], self.e['roles'], self.e['emojis'], [int(time.time() * 1000) << 12]
        la = self.d('GET', self.g + '/onboarding').get('prompts', [])   # les réponses déjà données par les membres tiennent à ces numéros : on les garde
        reponses = [(q, o) for q in la for o in q['options'] if o['role_ids']]   # une réponse se reconnaît au rôle qu'elle donne, une question à une de ses réponses
        deja = {**{o['role_ids'][0]: o['id'] for q, o in reponses}, **{'question_' + o['role_ids'][0]: q['id'] for q, o in reponses}}
        def numero(quoi):
            n[0] += 1; return deja.get(quoi, str(n[0]))
        def option(titre, desc, role, salons=(), unicode=None, perso=None):
            return dict(id=numero(r[role]), title=titre, description=desc, role_ids=[r[role]], channel_ids=list(salons), emoji_id=em.get(perso) if perso else None, emoji_name=perso or unicode, emoji_animated=False)
        coin = lambda l: [s[x['cle']] for c in P.PLAN if c['cle'] == 'coin_' + l for x in (c, *c['salons'])]   # la rubrique aussi : sans elle, une table ouverte plus tard n'apparaît pas dans la liste des gens
        emo = dict(rat='rat', toad='toad', owl='owl', snake='snake', suspect='possessed')
        q = lambda titre, options, seul, oblige: dict(id=numero('question_' + options[0]['role_ids'][0]), type=0, title=titre, options=options, single_select=seul, required=oblige, in_onboarding=True)
        c = dict(prompts=[q(T.QUESTIONS['langue'], [option(T.COINS[l]['nom'], T.COINS[l]['choix'], 'langue_' + l, coin(l), unicode=T.COINS[l]['drapeau']) for l in T.LANGUES], False, True),
                          q(T.QUESTIONS['bete'], [option(t, d, k, perso=emo[k]) for k, t, d in T.BETES], True, False),
                          q(T.QUESTIONS['reveil'], [option(t, d, k, unicode=e) for k, e, t, d in T.REVEILS], False, False)],
                 default_channel_ids=[s[k] for k in P.PAR_DEFAUT], enabled=True, mode=0)
        a = self.d('PUT', self.g + '/onboarding', c, tolere=True)
        if 'erreur' in a: print('questions d’arrivée REFUSÉES :', a); return False
        print('questions d’arrivée :', len(c['prompts'])); return True

    # -------------------------------------------------- filtres, réglages, portrait, invitations
    def filtres(self):
        la, s, r = {x['id']: x for x in self.d('GET', self.g + '/auto-moderation/rules')}, self.e['salons'], self.e['roles']
        for f in P.FILTRES:
            d = json.loads(json.dumps(f['donnees']))
            if f['cle'] == 'pub': d['allow_list'] = [x for k in ('tous', 'beta') if k in self.e['invitations'] for x in (f"*discord.gg/{self.e['invitations'][k]}*", f"*discord.com/invite/{self.e['invitations'][k]}*")]
            a = [dict(type=1, metadata=dict(custom_message=f['mot'])), dict(type=2, metadata=dict(channel_id=s['journal']))] + ([dict(type=3, metadata=dict(duration_seconds=f['pause']))] if 'pause' in f else [])
            c = dict(name=f['nom'], event_type=1, trigger_type=f['type'], trigger_metadata=d, actions=a, enabled=True, exempt_roles=[r['dev'], r['mod']], exempt_channels=[s['equipe']])
            i = self.e['filtres'].get(f['cle']) or next((k for k, x in la.items() if x['trigger_type'] == f['type'] and f['type'] != P.MOTS and x.get('creator_id') != DISCORD), None)   # la règle toute faite de Discord ne se retouche pas, la nôtre la remplace
            if i in la:
                if self.neuf('filtre_' + f['cle'], c): self.d('PATCH', f'{self.g}/auto-moderation/rules/{i}', {k: v for k, v in c.items() if k != 'trigger_type'})
            else: i = self.d('POST', self.g + '/auto-moderation/rules', c)['id']; self.neuf('filtre_' + f['cle'], c)
            self.e['filtres'][f['cle']] = i; self.garder()
        print(f"filtres : {len(self.e['filtres'])}")

    def reglages(self):
        s = self.e['salons']; icone = donnee('icone-512.png')
        c = dict(description=T.DESCRIPTION, system_channel_id=s['bonjour'], system_channel_flags=4, afk_channel_id=s['chambre145'], afk_timeout=900, rules_channel_id=s['regles'], public_updates_channel_id=s['journal'],
                 safety_alerts_channel_id=s['journal'], verification_level=2, explicit_content_filter=2, default_message_notifications=1, preferred_locale='fr', icon=icone)
        if self.neuf('reglages', c): self.d('PATCH', self.g, c); self.garder()
        c = dict(avatar=donnee('salem-avatar-512.png'), banner=donnee('salem-banniere-1360x480.png'))
        if self.neuf('salem', c): self.d('PATCH', '/users/@me', c); self.d('PATCH', '/applications/@me', dict(description=T.SALEM, icon=c['avatar'])); self.garder()
        self.d('PUT', f"{self.g}/members/{PROPRIETAIRE}/roles/{self.e['roles']['dev']}"); print('réglages, portrait de Salem, rôle Dev pour Loïc')

    def invitations(self):
        i, s = self.e['invitations'], self.e['salons']
        if 'tous' not in i: i['tous'] = self.d('POST', f"/channels/{s['accueil']}/invites", dict(max_age=0, max_uses=0, unique=True))['code']; self.garder()
        if 'beta' not in i: i['beta'] = self.d('POST', f"/channels/{s['beta_versions']}/invites", dict(max_age=0, max_uses=0, unique=True, role_ids=[self.e['roles']['beta']]))['code']; self.garder()
        n = dict(self._noms(), invitation='https://discord.gg/' + i['tous'], invitation_beta='https://discord.gg/' + i['beta'])
        m = self.poster('equipe', 'equipe', blocs(boite(texte(self._dire(T.EQUIPE_1, n)), trait(), texte(self._dire(T.EQUIPE_2, n))))); self.epingler('equipe', m); print('invitations :', i)

    def tout(self):
        self.roles(); self.emojis(); self.autocollants(); self.sons(); self.salons(); self.messages(); self.invitations(); self.filtres(); self.reglages(); ok = self.questions(); self.garder(); print(f'terminé, {self.d.appels} demandes'); return ok


def annoncer(fichier, *reste):
    d, e = Discord(), json.load(open(ETAT, encoding='utf8')); t = open(fichier, encoding='utf8').read().strip(); role = next((e['roles'][r] for r in reste if r in ('news', 'playtests', 'soirees')), None)
    inconnus = [r for r in reste if r not in ('news', 'playtests', 'soirees') and not os.path.isfile(r)]
    if inconnus: raise SystemExit(f'Rien n’est parti. Ni une image trouvée, ni un rôle à réveiller : {", ".join(inconnus)}')
    joint = [(os.path.basename(r), lire(r)) for r in reste if os.path.isfile(r)]
    if role: t = f'<@&{role}>\n' + t
    if len(t) > 2000: raise SystemExit(f'{len(t)} signes : Discord en accepte 2000 par message. Raccourcir, ou couper en deux.')
    m = dict(content=t, allowed_mentions=dict(roles=[role]) if role else {'parse': []})
    if joint: m['attachments'] = [dict(id=k, filename=n) for k, (n, _) in enumerate(joint)]
    r = d('POST', f"/channels/{e['salons']['annonces']}/messages", m, joint or None); print(f"https://discord.com/channels/{SERVEUR}/{e['salons']['annonces']}/{r['id']}")


def coulisse(quoi=None):
    c = Chantier(Discord(), False); partis, maintenant, salon = c.partis(), datetime.now(PARIS), c.e['salons']['coulisses']; lien = lambda i: f'https://discord.com/channels/{SERVEUR}/{salon}/{i}'
    dernier = max(partis.values(), default=None)
    if quoi == 'liste':
        for nom, quand in sorted(partis.items(), key=lambda x: x[1]): print('parti', f'{quand:%d/%m/%Y %H:%M}', nom, lien(c.e['messages']['reserve_' + nom]))
        prevus = R.calendrier(partis, (dernier or maintenant).date()); [print('prévu', f'{jour:%d/%m/%Y}', p['nom']) for jour, p in prevus]; print('soirs sans rien :', ', '.join(f'{d:%d/%m}' for d in R.trous(prevus)) or 'aucun')
        return
    if quoi: p = next((p for p in R.RESERVE if p['nom'] == quoi), None)
    elif dernier and (maintenant.date() - dernier.date()).days < R.TOUS_LES: print(f'Rien à publier : le dernier est parti le {dernier:%d/%m à %H:%M}.'); return
    else: p = R.suivant(partis, maintenant.date())
    if not p: raise SystemExit(f'« {quoi} » n’est pas dans reserve.py' if quoi else 'Rien de prêt pour ce soir : filmer et écrire la suite (coulisses/, reserve.py).')
    i = c.coulisse(p); c.garder()
    # on relit le message chez Discord : le texte entier, l'image, et les votes
    m = c.d('GET', f'/channels/{salon}/messages/{i}'); image, votes = m['attachments'], [r['emoji'] for r in m.get('reactions', []) if r['me']]
    assert m['content'] == R.texte(p) and len(image) == 1 and image[0]['width'] and image[0]['content_type'] == 'image/gif' and len(votes) >= len(p.get('votes', ())), (m['content'], image, votes)
    prevus = R.calendrier(c.partis(), maintenant.date())
    print(f"{p['nom']} : {lien(i)}\nimage {image[0]['width']} x {image[0]['height']}, {image[0]['size'] / 1e6:.1f} Mo, {len(votes)} vote(s)")
    print(f"il en reste {len(prevus)}" + (f", le prochain le {prevus[0][0]:%d/%m} ({prevus[0][1]['nom']}), le dernier le {prevus[-1][0]:%d/%m/%Y}, premier soir sans rien : {(R.trous(prevus) or ['aucun'])[0]}" if prevus else ' : filmer et écrire la suite'))


def essai_coulisses(c):   # à blanc : toute la réserve, jour après jour, avec les limites de Discord et les mots à ne pas dire
    noms = [p['nom'] for p in R.RESERVE]; assert len(noms) == len(set(noms)), 'deux posts du même nom'
    for p in R.RESERVE:
        dit = R.INTERDITS.search(R.texte(p) + ' ' + p['vu']); assert not dit, (p['nom'], dit[0])
        assert p['fr'].startswith('**') and '\'' not in R.texte(p) and len(p['vu']) <= 1024, p['nom']
        i = c.coulisse(p); assert c.coulisse(p) == i, 'publié deux fois'
    debut = datetime(2026, 12, 26).date(); prevus = R.calendrier({'sacre'}, debut); assert len(prevus) == len(noms) - 1, 'un post ne partirait jamais : ' + str(set(noms) - {p['nom'] for _, p in prevus})
    for jour, p in prevus:
        if 'jour' in p: assert p['jour'] == str(jour), (p['nom'], str(jour))
    sauf = lambda n: [x for x in noms if x != n]; assert R.suivant(noms, debut) is None and R.suivant(sauf('amoureux'), datetime(2027, 2, 15).date()) is None and R.suivant(sauf('foire'), datetime(2027, 2, 10).date())['nom'] == 'foire'
    print(f"sneak-peeks : {len(noms)} dans la réserve, le dernier le {prevus[-1][0]:%d/%m/%Y}, {len(R.trous(prevus))} soir(s) sans rien avant")


def tables():
    e, f = json.load(open(ETAT, encoding='utf8')), os.path.join(DOSSIER, 'tables-a-la-demande.json')
    salons = [dict(channel_id=e['salons']['creer_' + l], channel_name=T.COINS[l]['creer'], template=dict(name=T.COINS[l]['table'], status=None, limit=4, startAt=len(T.COINS[l]['tables']) + 1, above=True,
                                                                                                         defaultPrivate=None, inheritperms='category', textChannel=None)) for l in T.LANGUES]
    c = dict(avc_export_version=1, exported_at=time.strftime('%Y-%m-%dT%H:%M:%S.000Z', time.gmtime()), guild_id=SERVEUR, guild_name='Melchisedec', source_application_id=P.BOT_TABLES, source_fleet_channel_scope=None,
             settings=dict(control_panel=dict(panel=False), problem_alerts='quiet'), creator_channels=salons, adopted_channels=[])
    with open(f, 'w', encoding='utf8') as s: json.dump(c, s, ensure_ascii=False, indent=1)
    print(f)


# ================================================================ relire le serveur comme un nouveau
def verifier():
    d, e = Discord(), json.load(open(ETAT, encoding='utf8')); g = f'/guilds/{SERVEUR}'
    salons, roles = d('GET', g + '/channels'), {r['id']: r for r in d('GET', g + '/roles')}
    def vue(noms):
        ids = [e['roles'][n] for n in noms]; base = int(roles[SERVEUR]['permissions'])
        for i in ids: base |= int(roles[i]['permissions'])
        res = {}
        for c in salons:
            if base & P.BIT['ADMINISTRATOR']: res[c['id']] = -1; continue
            o, p = {x['id']: x for x in c['permission_overwrites']}, base
            if SERVEUR in o: p = p & ~int(o[SERVEUR]['deny']) | int(o[SERVEUR]['allow'])
            non = oui = 0
            for i in ids:
                if i in o: non |= int(o[i]['deny']); oui |= int(o[i]['allow'])
            p = p & ~non | oui; res[c['id']] = p if p & P.VOIR else 0
        return res
    cats = sorted((c for c in salons if c['type'] == 4), key=lambda c: c['position'])
    def montre(titre, noms):
        v = vue(noms); print('\n=== ' + titre)
        for k in cats:
            dedans = sorted((c for c in salons if c.get('parent_id') == k['id'] and v[c['id']]), key=lambda c: (c['type'] == 2, c['position']))
            if dedans: print(k['name']); [print('   ', c['name'], '' if v[c['id']] & (P.BIT['CONNECT'] if c['type'] == 2 else P.BIT['SEND_MESSAGES']) else '(lecture)', f"[{c['user_limit']} places]" if c.get('user_limit') else '') for c in dedans]
    montre('un nouveau qui n’a rien choisi', []); montre('un nouveau qui a choisi le français', ['langue_fr']); montre('un nouveau qui a coché le français et l’anglais', ['langue_fr', 'langue_en']); montre('un testeur', ['beta']); montre('un modérateur', ['mod'])
    if 'tables' in e['roles']: montre('le bot des tables', ['tables'])
    else: print('\nle bot des tables n’est pas encore sur le serveur')
    q = d('GET', g + '/onboarding'); print('\nquestions :', q['enabled'], [(p['title'], [(o['title'], len(o['role_ids']), len(o['channel_ids'])) for o in p['options']]) for p in q['prompts']], len(q['default_channel_ids']))


if __name__ == '__main__':
    quoi = sys.argv[1] if len(sys.argv) > 1 else 'essai'
    if quoi == 'verifier': verifier()
    elif quoi == 'annoncer': annoncer(*sys.argv[2:])
    elif quoi == 'coulisse': coulisse(*sys.argv[2:3])
    elif quoi == 'tables': tables()
    elif quoi not in ('essai', 'construire'): raise SystemExit(__doc__)
    else:
        a_blanc = quoi != 'construire'; c = Chantier(ABlanc() if a_blanc else Discord(), a_blanc)
        for etape in (sys.argv[2].split(',') if len(sys.argv) > 2 else ['tout']): getattr(c, etape)()
        c.garder()
        if a_blanc:   # relancé une seconde fois, le programme ne doit rien créer de plus ; entre les deux, le bot des tables arrive
            c.d.bot = [dict(id='2', name='Auto Voice Channels', managed=True, position=1, tags=dict(bot_id=P.BOT_TABLES))]; numeros = [(q['id'], [o['id'] for o in q['options']]) for q in c.d.arrivee['prompts']]
            avant, appels = (len(c.d.salons), len(c.d.roles), len(c.d.emojis), len(c.d.regles), c.d.fils, len(c.d.colles), len(c.d.sons)), c.d.appels; c.tout()
            assert avant == (len(c.d.salons), len(c.d.roles), len(c.d.emojis), len(c.d.regles), c.d.fils, len(c.d.colles), len(c.d.sons))
            assert numeros == [(q['id'], [o['id'] for o in q['options']]) for q in c.d.arrivee['prompts']], 'les numéros des questions d’arrivée ont changé'
            for s in c.d.salons.values():   # le bot des tables ne voit que les rubriques des langues et leurs salons vocaux
                o = {x['id']: x for x in s.get('permission_overwrites', [])}; voit = int(o['2']['allow']) & P.VOIR if '2' in o else not int(o.get(SERVEUR, {}).get('deny', 0)) & P.VOIR
                if s['type'] != 11: assert bool(voit) == (s['id'] in {c.e['salons'][x['cle']] for r in P.PLAN if r['cle'][5:] in T.LANGUES for x in (r, *r['salons']) if x.get('type', 4) in (P.VOCAL, P.CATEGORIE)}), s['name']
            print(f'second passage : rien en double {avant}, {c.d.appels - appels} demandes'); essai_coulisses(c)
