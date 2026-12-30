#include <jni.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "tinyasr.h"
#include "tinylid.h"
#define FN(x) Java_top_axing_shisheng_Engine_##x
#define STR(x) (*e)->GetStringUTFChars(e,x,0)
#define END(x,y) (*e)->ReleaseStringUTFChars(e,x,y)
JNIEXPORT jboolean JNICALL FN(english)(JNIEnv* e,jobject obj,jstring model,jstring pcm){
 const char *a=STR(model),*p=STR(pcm);
 char lang[80]={0};FILE *fp=fopen(a,"rb");
 if(fp){
 fseek(fp,0,SEEK_END);size_t n=ftell(fp);rewind(fp);
 unsigned char *b=malloc(n);
 TinylidModel *m=b&&fread(b,1,n,fp)==n?tinylid_load(b,n):NULL;free(b);fclose(fp);
 if(m){
 FILE *f=fopen(p,"rb");float *buf=malloc(480000*sizeof(float));float prob=0;
 if(f&&buf){while((n=fread(buf,sizeof(float),480000,f))>0){if(tinylid_detect(m,buf,n,"zh,en",lang,sizeof lang,&prob)==1)break;}}
 if(f)fclose(f);free(buf);tinylid_free(m);
 }}
 END(model,a);END(pcm,p);return !strcmp(lang,"en");
}
JNIEXPORT void JNICALL FN(decode)(JNIEnv* e,jobject obj,jstring model,jstring vad,jstring pcm,jstring language){
 const char *a=STR(model),*v=STR(vad),*p=STR(pcm),*l=STR(language);
 char err[512]={0};tinyasr_models *m=tinyasr_load_file(a,v,err,sizeof err);
 if(m)tinyasr_set_threads(m,2);
 tinyasr_file *f=m?tinyasr_file_new(m,l,4,err,sizeof err):NULL;
 FILE *in=fopen(p,"rb");float *buf=malloc(80000*sizeof(float));
 jmethodID receive=(*e)->GetMethodID(e,(*e)->GetObjectClass(e,obj),"receive","([BI)Z");
 if(!f||!in||!buf){(*e)->ThrowNew(e,(*e)->FindClass(e,"java/lang/IllegalStateException"),*err?err:"Cannot load audio or model");goto done;}
 fseek(in,0,SEEK_END);long total=ftell(in);rewind(in);
 for(;;){
 size_t n=fread(buf,sizeof(float),80000,in);
 if(n)tinyasr_file_push(f,buf,n);else tinyasr_file_finish(f);
 const char *s;do{
 s=tinyasr_file_next(f);int size=s?strlen(s):0;
 jbyteArray data=(*e)->NewByteArray(e,size);if(!data)goto done;
 if(size)(*e)->SetByteArrayRegion(e,data,0,size,(const jbyte*)s);
 jboolean more=(*e)->CallBooleanMethod(e,obj,receive,data,(jint)(ftell(in)*100/(total+1)));
 (*e)->DeleteLocalRef(e,data);
 if((*e)->ExceptionCheck(e)||!more)goto done;
 }while(s);
 if(!n)break;
 }
done:
 if(in)fclose(in);free(buf);if(f)tinyasr_file_free(f);if(m)tinyasr_free(m);
 END(model,a);END(vad,v);END(pcm,p);END(language,l);
}
