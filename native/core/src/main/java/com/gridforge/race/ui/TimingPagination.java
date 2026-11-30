package com.gridforge.race.ui;
public final class TimingPagination {
    private TimingPagination(){}
    public static int count(int size,int pageSize){return (size+pageSize-1)/pageSize;}
    public static int start(int page,int pageSize){return page*pageSize;}
    public static int end(int size,int page,int pageSize){return Math.min(size,start(page,pageSize)+pageSize);}
    public static int next(int size,int page,int pageSize){return (page+1)%count(size,pageSize);}
    public static String label(int size,int page,int pageSize){return "P"+(start(page,pageSize)+1)+"–"+end(size,page,pageSize);}
}
