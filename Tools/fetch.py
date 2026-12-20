"""Download source assets. Run from the project root. The game works offline."""
import requests, concurrent.futures, re, json, time

from pathlib import Path
work=Path('Work')
work.mkdir(exist_ok=True)
headers={'User-Agent':'BreakwaterUnityProject/1.0'}
def fetch(url, p):
    p=Path(p)
    if not p.exists():
        for i in range(3):
            try:
                r=requests.get(url,headers=headers,timeout=45)
                r.raise_for_status()
                p.parent.mkdir(parents=True,exist_ok=True)
                p.write_bytes(r.content)
                break
            except Exception:
                if i==2:raise
                time.sleep(.5)
    return p
def asset(name):
    meta=json.loads(fetch('https://api.polyhaven.com/files/'+name,work/(name+'.json')).read_bytes())
    if name in skies:
        fetch(meta['hdri']['4k']['hdr']['url'],Path('Assets/Art/SeaSky.hdr'))
    elif name in textures:
        k=textures[name]
        for t in ['Diffuse','nor_gl','arm']:
            fetch(meta[t][k]['jpg']['url'],work/name/(t+'.jpg'))
    else:
        info=meta['gltf']['1k']['gltf']
        for key,data in info['include'].items():
            dst=(work/name/key).resolve()
            assert dst.is_relative_to(work.resolve())
            fetch(data['url'],dst)
        fetch(info['url'],work/name/(name+'.gltf'))
def download(name):
    try:
        if name in sounds:
            session=requests.Session()
            session.headers.update(headers)
            page='https://kenney.nl/assets/'+name
            html=session.get(page,timeout=20).text
            link=re.search(r"data-download-id='(.*?)'",html)[1]
            url=session.get('https://kenney.nl/download-link/'+link,headers={'Referer':page},timeout=20).json()['url']
            fetch(url,work/(name+'.zip'))
        elif name in fonts:
            for t in (fonts[name],'OFL.txt'):
                fetch('https://raw.githubusercontent.com/google/fonts/main/ofl/'+name+'/'+t,work/name/t)
        else:asset(name)
        print('Ready',name,flush=True)
    except Exception as e:print('Failed',name,e,flush=True)
skies=['industrial_sunset_puresky']
textures={k:'1k' for k in 'concrete_wall_008 rusty_metal_04 corrugated_iron_02 metal_plate_02 denim_fabric_05 leather_white box_profile_metal_sheet'.split()}
textures.update({'hangar_concrete_floor':'2k','concrete_floor_worn_02':'2k'})
textures.update(rock_face_03='2k',blue_metal_plate='2k',rusty_painted_metal='1k')
marine_props='lifebuoy tool_cart coast_rocks_02 rock_07 boulder_01'.split()
props='old_military_crate concrete_road_barrier_02 barrel_03 utility_box_02 portable_generator propane_tank industrial_pastic_container power_box_01'.split()
sounds=['impact-sounds','sci-fi-sounds','interface-sounds']
fonts={'oswald':'Oswald[wght].ttf','ibmplexmono':'IBMPlexMono-Medium.ttf','inter':'Inter[opsz,wght].ttf'}
if __name__=='__main__':
    with concurrent.futures.ThreadPoolExecutor(5) as ex:list(ex.map(download,skies+list(fonts)+sounds+props+marine_props+list(textures)))


