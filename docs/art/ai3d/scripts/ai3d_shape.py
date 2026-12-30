import sys, os, time, shutil
from gradio_client import Client, handle_file
name, ref, steps, octree = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
outdir='/workspace/hexwrath-web/docs/art/ai3d/raw'
c=Client('tencent/Hunyuan3D-2.1', httpx_kwargs={'timeout':300})
for attempt in range(8):
    t=time.time()
    try:
        r=c.predict(image=handle_file(ref), mv_image_front=None, mv_image_back=None, mv_image_left=None, mv_image_right=None,
            steps=steps, guidance_scale=5.0, seed=1234, octree_resolution=octree, check_box_rembg=True, num_chunks=8000, randomize_seed=False,
            api_name='/shape_generation')
        mesh=r[0]
        path=mesh.get('value') if isinstance(mesh,dict) else mesh
        dst=f'{outdir}/{name}_s{steps}_o{octree}.glb'
        shutil.copy(path,dst)
        print('OK',name,'attempt',attempt,'time',round(time.time()-t,1),'stats',r[2],'saved',dst,os.path.getsize(dst),flush=True)
        break
    except Exception as e:
        msg=str(e)[:300]
        print('ERR',name,'attempt',attempt,type(e).__name__,msg,flush=True)
        if 'No GPU was available' in msg or 'quota' in msg.lower():
            time.sleep(3); continue
        break
