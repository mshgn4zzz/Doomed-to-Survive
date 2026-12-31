#include <libavformat/avformat.h>
#include <libavutil/avutil.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <math.h>
#define MAXLEN 50000
#define REQUIRE(ok) do { if(!(ok)){fprintf(stderr, "Check failed at line %d: %s\n",__LINE__,#ok); return 1;} } while(0)

int main(int argc,char** argv){
    REQUIRE(argc==4);
    int64_t timeline[MAXLEN] = {0};
    FILE* f=fopen(argv[1],"r");
    REQUIRE(f);
    int n = 0, col, counter, previous = -1, period = -1;
    double raw,delta,clock=0;
    char line[1500];
    const int base=90000;
    while(fgets(line,sizeof line,f)){
        char scene[50];
        int beat;
        REQUIRE(sscanf(line,"%d%d%lf%lf%49s%d",&col,&counter,&raw,&delta,scene,&beat)==6);
        REQUIRE(n==col && (previous<0 || previous+1==counter) && n<MAXLEN-2);
        previous=counter;
        double dt=beat==10 ? (1.0/60.0) : fmin(.09,raw);
        if(n>0) clock+=dt;
        timeline[n]=llround(clock*base);
        if(beat!=period){
            printf("frame %4d: %9.4f, %s %d\n",n,clock,scene,beat);
            period=beat;
        }
        REQUIRE(n==0||timeline[n]>timeline[n-1]);
        n++;
    }
    fclose(f);
    REQUIRE(period==10 && n>1000);
    timeline[n]=timeline[n-1]+base/60;

    AVFormatContext* src = NULL;
    AVFormatContext* dst = NULL;
    REQUIRE(avformat_open_input(&src,argv[2],NULL,NULL)>=0);
    REQUIRE(avformat_find_stream_info(src,NULL)>=0);
    REQUIRE(src->nb_streams==1);
    AVStream* original=src->streams[0];
    REQUIRE(avformat_alloc_output_context2(&dst,NULL,"mp4",argv[3])>=0);
    AVStream* out=avformat_new_stream(dst,NULL);
    REQUIRE(out);
    REQUIRE(avcodec_parameters_copy(out->codecpar,original->codecpar)>=0);
    out->codecpar->codec_tag=0;
    out->time_base=(AVRational){1,base};
    av_dict_set(&dst->metadata,"title","Обречённые выживать · Пролог",0);
    REQUIRE(avio_open(&dst->pb,argv[3],AVIO_FLAG_WRITE)>=0);
    AVDictionary* options=NULL;
    av_dict_set(&options,"movflags","+faststart",0);
    REQUIRE(avformat_write_header(dst,&options)>=0);
    av_dict_free(&options);
    REQUIRE(out->time_base.num==1 && out->time_base.den==base);
    AVPacket* pkt=av_packet_alloc();
    int total=0;
    int hits[MAXLEN]={0};
    while(av_read_frame(src,pkt)>=0){
        REQUIRE(pkt->pts!=AV_NOPTS_VALUE);
        int idx=(int)av_rescale_q(pkt->pts,original->time_base,(AVRational){1,60});
        int dts=total-2;
        REQUIRE(idx>=0 && idx<n && idx>=dts && hits[idx]==0);
        hits[idx]++;
        pkt->pts=timeline[idx];
        pkt->dts=dts<0 ? dts*(base/60) : timeline[dts];
        pkt->duration=timeline[idx+1]-timeline[idx];
        pkt->pos=-1;
        REQUIRE(av_interleaved_write_frame(dst,pkt)>=0);
        total++;
        av_packet_unref(pkt);
    }
    REQUIRE(total==n);
    REQUIRE(av_write_trailer(dst)>=0);
    av_packet_free(&pkt);
    avio_closep(&dst->pb);
    avformat_free_context(dst);
    avformat_close_input(&src);
    printf("Preserved all %d packets at recorded game times. Duration %.5f.\n",n,(double)timeline[n]/base);
    return 0;
}
