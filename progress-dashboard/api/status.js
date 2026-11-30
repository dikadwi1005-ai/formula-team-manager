'use strict';
const {readProgress}=require('../lib/github');
module.exports=async function handler(req,res){
 res.setHeader('Cache-Control','private, no-store, max-age=0');
 res.setHeader('Content-Type','application/json; charset=utf-8');
 if(req.method!=='GET'){res.setHeader('Allow','GET');return res.status(405).json({error:'METHOD_NOT_ALLOWED'});}
 const token=process.env.GITHUB_PROGRESS_TOKEN;
 if(!token)return res.status(503).json({error:'GITHUB_TOKEN_REQUIRED',message:'Token read-only untuk repo private belum dikonfigurasi di server.'});
 try{return res.status(200).json(await readProgress(token));}
 catch(e){return res.status(502).json({error:'GITHUB_UNAVAILABLE',message:e.status===401||e.status===403||e.status===404?'GitHub menolak akses. Periksa izin Actions: read dan Contents: read.':'GitHub belum merespons. Menampilkan data terakhir.'});}
};
