using System;
using System.Drawing;
using System.IO;

namespace GUI_DAT_KTLT
{
    /// <summary>
    /// Logo Đại học Bách khoa Hà Nội (JPEG 120x180) nhúng sẵn dạng base64
    /// → không cần thêm file ảnh hay Resources vào project.
    /// Muốn đổi logo: thay chuỗi base64 hoặc gán trực tiếp pbLogo.Image trong Form1.
    /// </summary>
    public static class LogoData
    {
        private static readonly string[] Lines = new string[]
        {
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMU",
            "FRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQU",
            "FBQUFBQUFBT/wAARCAC0AHgDASIAAhEBAxEB/8QAHQABAAEEAwEAAAAAAAAAAAAAAAcCBggJAwQFAf/EAE4QAAECBQEDBAsMCQMD",
            "BQAAAAECAwAEBQYRBxITIQgxQVEUFyIyN1JhcnWxsxUYM0JUVnGBk5XS0xYjNDZDU2KRkiRjoQkloiY1RmXB/8QAHAEAAQUBAQEA",
            "AAAAAAAAAAAABgADBAUHCAEC/8QAOxEAAQIEAwQGCQQCAgMAAAAAAQIDAAQRIQUSMQYTQVEiMmFxgZEHFDRSU3KhsdEVI0KSwfAW",
            "M2KCov/aAAwDAQACEQMRAD8Ax8hCEAkd5whHPIybtRnZeUYSVvzDqGW0jpUpQA/5Mdq46HMWxcFSpE2MTMjMLl3McxKTjI8h4H64",
            "b3iN5uq9KladkfGdOfd1vrTsjzoqb+EQP6h64pipv4VHnD1w7HqtDG5KV0K05XLNKNhW2SUJJPuUx1D+mOXtEab/ADCtv7qY/DF6",
            "yf7Gz5ifUIivlEa5u6D25Rqo1QlXA7U6m3TG5ZM0Jcha0qUk7RSrpSBjywaKDaElSgKDsjieWdxGdmEy0u4orUaAZiPqSBHv9ojT",
            "f5hW391Mfhj52idNsfuHbX3Wx+GIvoXK8RO2FqZW6xacxQ6zYat3PUh2cQ6HFklKEpdSnAJUkpPA44EZBjzXeWolnQyragO2gtud",
            "plaTRpmiLnwFIUQkhZc3fUocNnr4wzvGBy0rpyi3/TcfJKRm6wR1/wCSgCP5XBBBrpcXiYzoTpuP/gVtfdbH4YdojTf5hW391Mfh",
            "i19ZOUENJWLDcNCNU/SmosyAAmd12NvAg7fenaxt83DmiP6vy3Jak0G9J521HlzdCuNNtScoidGJ59RcwtSij9UnDROMK5wI+lLY",
            "SSDTy8Ybl5HHJptLrJUUq06f/ll97nb66XiaO0Rpvj9wrb+6mPww7Q+nHzCtv7qY/DEIOcuNukWZdMxXbNmKfd9v1ZmjPUNqdS62",
            "4+7t7BD4TgJG7XngeYYznhI+gmvz2rlXuugVi31WxdNszCGJ+QE2mab7rawUuJA6UkEY6sE5jxK2FkJTSp7IUxIY5KsrmHSoITqc",
            "9eVxRVx0k3FRcXjoa46MWFSNG73nZGyqBJzcvRZt1mYZprKFtrDSiFJUE5BB6RCL05QXgMv/ANBTnsVQiunUpCxQcI1X0ezLzko+",
            "XFk9IaknhGmmOWVLAmWjNJdXL7Q3iWFBKynp2SQQD9IxHFCB8iopG4kVtGT+jGktiVWo066KFX6hU3Ke6HVSE4hpC2nMHZDiQMjB",
            "4gjgccDHpa1aSWU7UZ27rir85ReyAhKmZdLai84lOO4SQVKUQBkDqycRGGlOp9J0jsepzbbSalc9Ve2WpYHCGGWxhKnVdAKishI4",
            "nA5hxjsagauU3V3TZMvUmW6bdNLeTMtBPwM0g9w4GyeKVYIVsHxeBMZA5h2MfrXrCXV7kHJm6OYJNzanVCrZqdsZ6uUxD9Q3oWrd",
            "g5c1q0425V407Yh+pmSM897nJmEyW1+qE2pJdx1q2QBnyDm8sddv4VHnD1xTFTfwqPOHrjX0jKAIP6URSN5kn+xs+Yn1CMTP+orT",
            "Zd+x7GnJlcyhti4W2nDLrWAlpbai4rCfjAI7lXOOOOeMtJL9jZ8xPqEcimkq5wD9IzBs63vUFHOOJ8Lnzhc+3OBObIdK0ramtDz5",
            "Rq9rtQeqOn2sczRZWefo163jTqfSZqZbWhU42hbzh4rGScBvaJ6VceOY6WolQq0ha+udtVmkijVJdepdWNMYdMw2wpSlJWlLgACx",
            "hTXECNotTpaKnTZmTLrssHmltb6WVsOt7QI2kK+KoZyD0GPMs6z2rPt2UpIqVRrQlwodm1iY7JmncqKu7cIBVjOB5ABEEyZNs3+m",
            "v5g6b2zbQM3q9wpJAzGvR3dDWlNGwDbU1FAKHFHlv0sVq29FpBZeQzNVtiXcWxkLQlbTaSpJHekAkg9BjHmes+bpWnWorEjLT0/I",
            "W7qNKuTD60qeeTLNJmG96sgZV8XKus5jac4G0DKgnCePHojx3X6Zd9GqErIVVK2nm3JZyapUyneMqUkjKVpzsrGcg9BEOOygcWVV",
            "ufxSIOGbWOSEoiVDNUpNSa81hXLlUa9vZGtO9abUL0oOrV/UemT03as3eslPsTwllpC5dCpgrcCSM7Kd43k44bQzjjjM3k3auzus",
            "N3X9U5WgSMnaLE4hmlVpiSXLvVHviouFXflI2eOBjaiYbQtVu0LZkqK3UKhVW5VBQJuqv7+ZdBJPdrwNrnxzcwEew0yllISgBKQM",
            "AAYA+qPpqXLagrN3/X8xExbaFrEWFS240shWbRPQFxQVUQgX0uejoYsPlBeAy/8A0FOexVCHKC8Bl/8AoKc9iqERJ7rjujQPR17G",
            "/wDMPtGmmEIQOxvcIQhChQipv4VHnD1xTFTfwqPOHrj2PlWhjebJfsjPmJ9Qjnjgkv2RnzE+oQnJpqSlnZh91DDLSStx1xQSlCQM",
            "kkngAB0mDmOEDdVo5VHGOqLM1D1ZoGmsqyapMLeqE1kSdKk0b2cm1DobbHEgdKzhKelQiMbx5Q05cpckNO0oVKklDl1TrRVLJ6D2",
            "K0cGYV/WcNjrXzRGqZWm2v2XV6jPqdnptSUzdYqr+3MzSs9ykrOOGeZtACRzBMZdtHt5JYQTLSY3z/IaA9pHHsF+6C/D9n1uELnK",
            "pHujrHv9379g1jg1Rvy6tQqvb7VyzKKDaU9PKl3bfknsoc/VLUyibfGN4VrAGwnDecJ7vOY71uUti0tSrKftyTZpVVnKm3JOy8i0",
            "GRNSRSozAcQkAKShI2wojuVJTgjOD2atLSU3TZpmptsO08tqMwiaALWwBlRVnhgAZ8mIvPks6SSFHRO385TjJTdaaDVLl3lLU5LU",
            "8HKFHbJIW8cOEdCd2noMZxsu/ie1uMtzr7yhubmnVpWoTqKV00NQILJyYlpDD1JCcooUhIFlE11424k1sBetIyJHMI+whHTMZFEf",
            "8oLwGX/6CnPYqhDlBeAy/wD0FOexVCKae647o3j0dexv/MPtGmmEIQOxvcIQhChQipv4VHnD1xTwAyTgdZiU9P8AQmoXBJCu3FNJ",
            "ta2W8LVNzhCHHE8/cJVwAPjK+oKiDOT0vh7e9mVUH1J5Aak9giHNTLMq3neVQfU9gHGNnt+6x0LTeWlJR8u1WvTLIVK0SnAOTTww",
            "O6IJAbbHS4shI6yeEY+31ctRvRldT1BqMpI0JpYU1QGXtmntHPc79ZwZpzm4KARnvUE8Y5LA08uS7A67a9KXTJGdUHJm67oDinp0",
            "8P1iWlEPPnHMVltAHe8OETpY2gFuWhPM1afD1z3E3xTVqvsuKZP+w0AG2R5iQesmK+YRtBtV0EVlJU8/+xQ7v4g8qjxjlpJw3Ar1",
            "zu9mo7uCPqrsvSIdtq0ry1FShdDpf6P0ZQGK5X2FIKkdbEpwcXw5i4W09QMW/eem9Ap2pNPpTL01cE/QEoqFUrVTWHHDNLSex5dp",
            "AAQyhKdp5SUJHO1kmMqdQryk9O7Mq1wziVOtyTJWlhHfvukhLbSf6lrKUjyqjFFt2pUKjhx5pNXvCtThWWEHHZlSfOdgHobTjGfi",
            "ttZ6IGtosLw/ZeQRh2FN5pqYOUKN104mvCtaWoL9kT8JnpmeWqYPQQLAC1SdSTxoNeFSDSLity0u2veyLbUkrt+nBucryuh1JO0x",
            "JZ/3CnbWP5acfxBGWbaQhCQAAAOYDmizdKNOmNNrPlqZvuzai4tU1UZ8jCpuaXxccPUM4CR8VKUjoi8xGpbMYC1s9hyJRN1m6jzV",
            "x8BoOyAvF5/15+iD+2mye3mfH7UHCPsIQgsiiiP+UF4DL/8AQU57FUIcoLwGX/6CnPYqhFNPdcd0bx6OvY3/AJh9o00whCB2N7hH",
            "pUO3p+4phbUk0lSWhtPTDyw2ywnxnHFYSkfSePQDHnpICgVJ2h0jOMx2pyqzM7LtSy3NmUaO03KtjZaQevZHOf6jk+WGnN4RRux5",
            "nh4cfMQ0vORRFjzP44+cX3TK/aem6kvU6WbvK4kcRPTbZRTpVXW02cKdI8ZWB1CLYuq+q9fdTRN1ypvT6wsFDajstN8fiIHcp+oZ",
            "8sW/FbQJdRw+MPXEJnD2W3d+oZnPeVc9w4JHYKRFRKNtqLiukvmbnw5DujeVJpzLMq5yUJyT9AjnVzRwSa8SjPmJ9Qi3dS76ltO7",
            "IqtemGzMGVbAYlU8FTL6yENMp8q1qSn640pS0oSVqNANY4gQ2p10NtipUaDvMQtrfcxvHUSUttlQVSbaKJ6ewe5cn1pO4bPXumyX",
            "T/U411R6HJ5s03TVF6hzyCZJKFylvNLH8E8HpzHW6Rso6m0g/wAQxGVqWRUL6rMvZr8wqYmJ4qq921Jkkfq3VkuISroU+sFpHSGk",
            "LI70RmRT5NmnSjUrLNIYl2UJbbabSEpQkDASAOYAAACMs2flVY7iju0kyOhdLIPuixV48O89kHGKzCMMlE4cwekRc9h1/sf/AJoN",
            "DHYAwMR9hCNWgChCEIUKI/5QXgMv/wBBTnsVQhygvAZf/oKc9iqEU091x3RvHo69jf8AmH2jTTCEIHY3uEIRP+mnJrYvHTv3Uqk3",
            "MU2qT6t7IKQNpLbIGElaD3wWePOCBjHPFTieKyuENB6bVRJIHP6dmpivnZ9jD0Bx80BNP97ogWWlnp2YbYl2XJh9w7KGmklS1nqA",
            "HExk7oLom3LUKpzF7WqxvnH21ShqKElaWwjuuGe57rHA8YtOt3nRdBmnbes1pmo3SlO7qVwTCAvdr6W2xzcOrmHTtHOIgrN1Vm6J",
            "4TFWqk5UXVLBzMPKUBx6E8w+gCB+aTP7QMFEudw0aEKNc5oa1ABGUHtNSOAiof8AWsWZKWf22zoTXMaXsARQHtNTG0WyL9m5C4WF",
            "VqrTPueG1JKXiVJBx3PDEWZrxqTLXPd8tLSRVU6LbJbcDEqdpVQq742ZeXR1qQhefIp9JPeGJv1Qu2QsfTmdrE3INVJ5tpDMnIuI",
            "CjNTLmEMtAHxlqSPIMnojHjRLTKtVlDd2SjzUyzQZl5UjtN5TVKgoq7Mmx0bKVFbTXkCyCO5MOv4bieEyisGL5mEOVUogHeBApmA",
            "qog5uqkWNyRpHO+HqlnCvFHEZMnRTexUe4C/DsrX+MZBaK6bL08tVSagpuYuKpudm1aab71b5AAbQf5baQG0DqTnnUYkIDERBTtZ",
            "Zl+4ZRublm5KnE7p5IyVJUeG0SeYA9HVmJeQraGc5jQ8AxnDMVYU3hh6DVE0pSlrWN6cB3GA/EW5lLxdmusu/wDvdy4RVCEIKYq4",
            "QhCFCiP+UF4DL/8AQU57FUIcoLwGX/6CnPYqhFNPdcd0bx6OvY3/AJh9o00whCB2N7itlaWnm1raS8hKgpTSydlYB4pOOODzcIy4",
            "mdczN6GT90ylONHnUr9zJZkKCkJeOEhTZ8VIJIBHDZx5YxEiYq+Crkt2uWu8TXHw9jxv1uMwGbRyEvOrlN+mv7gHgQSRTS+UCBzF",
            "5VmZVL7wV6YHgak+dBEPqUVKKlKKlE5KlHJJ6STBvg4jzh64pipCihQUkZUkhQGM5I5uHTBmLQQnSNkmrVQn9a9ZKPp1RJhxiUoz",
            "Ydn5tk/szqmwHns+O004Gm/92ZJ/hGMnaDQ5G2qJJUmmSqJKnSTKJeXl2xhLbaRhKR9QiK+TBpFM6a2IJ+ukzF415Qn6vMrO0oLV",
            "lSWs9SdtRPWpSz0iJmMFMrLlClzDg6a9ewDQeGveSY4vxeZbUpMlLGrTVgfeV/JXidOQ74hfUmz0LvWn7laZZurr2FKUnKUu5AJx",
            "5cj68xLNCpyqTSZaTU+5NFhARvnR3SsdcWbqqQZm2Aj4U1JBT/xn/wDIkBPTAfgOGysnjWJOMpooqQa8OknMRTTWp535RGm3nHJV",
            "hKjYA/Q0+0VQhCNCinhCEIUKI/5QXgMv/wBBTnsVQhygvAZf/oKc9iqEU091x3RvHo69jf8AmH2jTTCEIHY3uK2UtrebS85uWioB",
            "bgSVbCc8VYHPgccRmE/onI9pKdtejTzlTVMgVGUm3iAlx/CVJKQOCUqAAxx77JMYdRNenPKPfsSwFUR6nKqk9KrKae44vZaQ0cnZ",
            "c6SEq5gOcHGRiAjaiSxKZQw5hxqpCwctqHkanl36E+IzjctOPpaXJm6VA058j4f5iF3mnJd1bTramnW1FC21jCkqBwQR0EHhBr4V",
            "HnD1xOtRolvcoZr3UocxLW/fZQDOUqZXstTqgOK0K6/KMnxh8aIvrumd12tOBqp2/UJfZWBvEsFxs8ecLRkH+8Xcli7Ewdy8d28N",
            "UKNDXs94ciIsGMQbeBbc6Dg1SbHw5jkRG6aSH+lZ8xPqEcyjgR46rlpdMkW1zNQlWQG0986M8w6OeLQqd8T95OLplqsObCu5eqbq",
            "SlDY6dny/wDPUOmDafxySkBlKs7h6qE3Uo8gB9zQDUmOL25R14kgUTxJ0HjFsajXpt3pKOSe7ebpKu5C+KFO5yrm6uA+kRMNCnH6",
            "hSZWZmZcyj7rYWpkq2tgnozEd03RlEhX5KYdnBNyDXduNuJwpSxzDqKc8evo4xKKOmBXZOSxhubnZ7FehvVWRYiwF6jkKJF+BqNI",
            "nYg7KltpqXvlGv8Aj/MVQhCNLikhCEIUKI/5QXgMv/0FOexVCHKC8Bl/+gpz2KoRTT3XHdG8ejr2N/5h9o00wirdqxnZVjzTDdq8",
            "VX+JgbzDnG9VEUwirdq8VX+Jj7u1eKr/ABMLMnnCqIpSooUlSSUqSchQOCD1g9EZHaB65ydFolSlbwuaZLofbEkJrePKDez3QCgC",
            "cZxzmMct2rxVf4mDfB5CeZQUCQeB54psVwqWxmXMs/pa4pUUNbEg+MVk/Is4gyWnfMUrG2axdNZ9NeYcrNJSadu1E7xSSCrA2eAO",
            "YmeVkmJJlLMuyhhpPMhtISB9Qi06hqpZlrvIkaxddFpk82hG3Lzc+026nKQRlJVkfXHW7e2nPz7t37zZ/FBRgOA4fs2wWJY1JNSV",
            "UzcLVAFo47mzPYgoOKbVThQGkX3sgwAxFidvbTn592795s/ih29tOfn3bv3mz+KCjete8POIPqM18JX9TF+Qiw+3tpz8+7d+82fx",
            "Q7e2nPz7t37zZ/FC3zfvDzheozXwlf1MX5CLD7e2nPz7t37zZ/FDt7ac/Pu3fvNn8ULfN+8POF6jNfCV/Uxx8oLwGX/6CnPYqhFm",
            "a46zWHVtG73kpK86DNzkxRptplhmotKW4stKASkBWSSeiEVM4tKlihGkbn6Ppd5qUfDiCOkNQRwiINPwP0Dts4H/ALbLdA/lJi4N",
            "gn4n/jHgaffuJbPo2W9mmMWXV1q5r11BR+l1SpTVHTOzrKBNubC926QloDbGyDnAx5OEceyWEHFpmZq7kCDUmhOqqcIel5AzzzxK",
            "8oSa6E6mnCMxCP6R/YRbtBvBFw3FW6YxSpxlmlOBlyoPthDDznSlvPFWOOTjHDyiIz0vv+rTPJ8rVdqs25MzdPbm22Zt1WXFhKBs",
            "ZV0kKVjPPwEWDoZc9fp+o9rs1it1Coylcpzxbam5lxxKTlwJ4KJGcsnj/VExrZxwNTpcUCpmoGtykZiR/wCo46Vh9GELCJgqUKt1",
            "HG5FzTwHGMrAnJwEgnyJi3L10/o1+Up6TqUiyt4pO5mw2N8wv4q0q5+Bwccx5iIhK8KtcOpWuc/ZstcM5b9MkG3d32CojaU20FlS",
            "sFJUVFWOJ4AcI8Omag3bMaH3YxU5upMz1NmJPsWoO7xp/duO4UjbOCrGzz8+FYMPSuzk2yGZhmYCXDuzQVqkLNEmuh7QIcawd9G7",
            "cQ6Ao5TS9QFGgNePaIyaoVvSlAkES7DKVOnu35haQXZh08VuuKPFSlKyST1x6OwnxE/4iMQr0vqsM6L2E/LXFOpqTjs72U41PK3y",
            "gFdxvMK2voz9UZWuOKFtrXtHedglW1njndZznrzFVi+ETEnlffdzKcWsca1SqhN+eoiBO4e7KBK1qrmKh/U0+sehuk/y0/4iG6Gc",
            "btOfMEYV0XVOvs6XT9Nbq9Rm63VKow0w4ZlankNJbBUEKzkbSyhPDrMXprkq4NOLSsanN3BUxUCzMKnZlE44FOuktk5OeISSQOoD",
            "yxcL2PfbmUSq3wFLUQLG4SnMVa6Vt3xYqwF1DyWFOCqiQLG4AqT3cIyg3acZ3aceaIBtJBIbSQOpIjHesXZUH+U7blPlK1MOUl7s",
            "NK5dibKmFkskqykHZJzz+WLNcuG6tSl35cJuioUhu3mTMy8hJuqS2U7xSQjuVDHBOSriSTEdrZR5YStbwSkpSokg2zqypFBcmo8I",
            "abwR1QSpTgAKUmtDbMaAU74y62E+In/EQLQHO2kfSgRBNP1QqlU5M1Xrs5Mq92GUu05M4g7C1rK0oQ5kYwrC+cdIzHgcnu4a3Jaj",
            "mj1mrTlQRUqK3Osomn1uBBIS6MBRPHZKhnpxET/jcymXmXlrALJUKXvlpUg+Ihn9IeDTzilAFskU50pWndWJu1PQkabXUdlI/wC1",
            "zHHZH8swj7qj4Nbq9FzHszCDnYMn1V75h9oKtlT+w53/AOI7Onv7iWz6NlvZpjE2XtWj3RqBqV7szRlG5BufnJdYeS2C8l4hIOe+",
            "BzzDiYyy0/4WHbXo2W9kmLOqvJvsas1SaqE1Jzq5maeW+4UzqwNtSipWB0cTAng2LsYVNTe+UpOc0BSASKKrxIgdw+fakXn94SM2",
            "hAqRRVeYiGJO9J13ktVKUm3MkVRqmS52QnDRCHVJ4DjjCvLxi3XrtNOremc57kz1K9w5dhhbs2jZTMgPbSnG+AynDiv7iMnK1oja",
            "datSQtxUo/JUiTeVMNsyb5QVOKSQVLUQSo4J4mOe99ILe1AlaVL1ZM5uqY0WZbsaY3ZSkhIweBz3iYvmdqMKQtVWlZVrcUewKTlF",
            "q0JI15VizaxqSSo1QaKUsnsBFBat+3lEQ0SZZp3K4uF191DDYE0Qp1QQD/p0EcT1gZjrXTrFPataOXiqapjVPbkHpFKFtPKcCyt7",
            "JB2gMcEj+8S/fGiFq6gTLE1VJaYTOtNJZ7Kln9244hIwkL4EKx14zHP2nbXRY79psSjstSH3EvPbl4h5xaVAhSnDkk8B9XAYiAMc",
            "wlRl5lxCi6gNJ0skNmpIvfMLUIiJ+pSKiy8pJLiQgdwSbkXvXlQRiJdFlSNG0ytO4mHH1T1YXNImELKdhIbVhOzgZ+nJMZvOn/0u",
            "s/8A159jFnVXQa1axa9Ht+YTP+51JU6qWCJrC8uHKtpWOPki/lSjapIyhB3Ja3OM8dnZ2ef6Ir8fx5nFkMBJJKFrNx/EqqkeAFIj",
            "YpiiJ5LdCSUqUb8ibfSNfVLoFRRarlzyq0oZkJ2XlsgnbQ6pBcQryAFAH0mJi5TFwtXZbOn1aZxsT0q+/gdCiGtofUrI+qJrp+h1",
            "pUu1KpbjEpNe5dRcbdfQuaUpe2jGyUq504xHUqfJ9tGrUKlUh5FREjTFPKlkonTtJ3pClgkg5GRwHRkwUu7XYdMzzM24FDdKVSw6",
            "ikUvfXN9OMXTmPSj0y2+sHoE0sOqU0561iEqPZMhp9ylrUo9OcfdlkvSr4VMEFW040pSuYAYz5I87T2aZkrR1jYmHUMPLkClLbqg",
            "lSlb9wYAPEnJAx5YyVndJ6DP31J3a6Jv3YlA2GimYw13CSlOUY48D1x5V1cn6zLvri6tOyUwzOOr23+xJgtJeV4yhg4J6SnBMRBt",
            "VJP5UzJVdDYUqgJzIWVcxUGuvDlEcY3Lu5Q9mulFTQdZKs3Pjz+kY8T1SVJ8mWQkMlCqjcL5GfjJbSCT5RtbP9o79Ju8Na3WPUDS",
            "Z2htsy8nTFsz6Nha0hBYKxwHcnaH9oyGubRi17qp9FkJmVflZGjhSZSWknt0hIJBORg570cTx4nrjmvbSSgagVqQqtV7ME7IoCGV",
            "y0xuwAF7YyMHODCTtThq0qQ42r9wulR5Z7C1aGwFeXCsejGpNQIWg9LeV7M2nG9qV5R3NURjTW6geBFLmPZmEfdUe603usnppkyf",
            "/AwidsH7K98w+0T9lfZ3O8faMe6Hyiblo9FkJBmUpamZWXbYQpxlZUUpSAM4WOOBHe983dXyKk/YOfmQhEGYk5YvLJaTqeA5xWus",
            "NbxXQGvIQ983dXyKk/YOfmQ983dXyKk/YOfmQhEf1KV+EnyH4hrcM+4PIQ983dXyKk/YOfmQ983dXyKk/YOfmQhC9SlfhJ8h+IW4",
            "Z9weQh75u6vkVJ+wc/Mh75u6vkVJ+wc/MhCF6lK/CT5D8Qtwz7g8hD3zd1fIqT9g5+ZD3zd1fIqT9g5+ZCEL1KV+EnyH4hbhn3B5",
            "CHvm7q+RUn7Bz8yHvm7q+RUn7Bz8yEIXqUr8JPkPxC3DPuDyEPfN3V8ipP2Dn5kPfN3V8ipP2Dn5kIQvUpX4SfIfiFuGfcHkI864",
            "uUJclfoFSpkxK0xEvOSzjDim2VhQSpJBwSs8fqhCEHOz7TbLKw2kC/AU4QTYQlLbawgUvw7o/9k="
        };

        public static Image Load()
        {
            byte[] bytes = Convert.FromBase64String(string.Concat(Lines));
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image img = Image.FromStream(ms))
            {
                return new Bitmap(img);   // bản sao độc lập với stream
            }
        }
    }
}