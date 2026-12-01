LOCAL_PATH := $(call my-dir)

include $(CLEAR_VARS)
LOCAL_MODULE    := swe
LOCAL_SRC_FILES := \
    src/swecl.c \
    src/swehel.c \
    src/swehouse.c \
    src/swemmoon.c \
    src/swemplan.c \
    src/sweph.c \
    src/swephlib.c \
	src/swedate.c
	
LOCAL_CFLAGS    := -O2 -fPIC -DNO_JPL -fvisibility=default -DDO_OCCULTATION=1
LOCAL_CPPFLAGS  += -DNO_JPL -DDO_OCCULTATION=1
LOCAL_LDLIBS    := -lm
include $(BUILD_SHARED_LIBRARY)
