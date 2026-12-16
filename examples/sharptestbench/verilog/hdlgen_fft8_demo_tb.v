`timescale 1ns/1ps
module hdlgen_fft8_demo_tb;
    reg clk = 0; reg rst = 1; reg start = 0;
    reg signed [15:0] in_re_0 = 0;
    reg signed [15:0] in_im_0 = 0;
    reg signed [15:0] in_re_1 = 0;
    reg signed [15:0] in_im_1 = 0;
    reg signed [15:0] in_re_2 = 0;
    reg signed [15:0] in_im_2 = 0;
    reg signed [15:0] in_re_3 = 0;
    reg signed [15:0] in_im_3 = 0;
    reg signed [15:0] in_re_4 = 0;
    reg signed [15:0] in_im_4 = 0;
    reg signed [15:0] in_re_5 = 0;
    reg signed [15:0] in_im_5 = 0;
    reg signed [15:0] in_re_6 = 0;
    reg signed [15:0] in_im_6 = 0;
    reg signed [15:0] in_re_7 = 0;
    reg signed [15:0] in_im_7 = 0;
    wire done;
    wire signed [15:0] out_re_0;
    wire signed [15:0] out_im_0;
    wire signed [15:0] out_re_1;
    wire signed [15:0] out_im_1;
    wire signed [15:0] out_re_2;
    wire signed [15:0] out_im_2;
    wire signed [15:0] out_re_3;
    wire signed [15:0] out_im_3;
    wire signed [15:0] out_re_4;
    wire signed [15:0] out_im_4;
    wire signed [15:0] out_re_5;
    wire signed [15:0] out_im_5;
    wire signed [15:0] out_re_6;
    wire signed [15:0] out_im_6;
    wire signed [15:0] out_re_7;
    wire signed [15:0] out_im_7;
    always #5 clk = ~clk;
    hdlgen_fft8_demo dut (.clk(clk), .rst(rst), .start(start), .done(done)
        , .in_re_0(in_re_0), .in_im_0(in_im_0), .out_re_0(out_re_0), .out_im_0(out_im_0)
        , .in_re_1(in_re_1), .in_im_1(in_im_1), .out_re_1(out_re_1), .out_im_1(out_im_1)
        , .in_re_2(in_re_2), .in_im_2(in_im_2), .out_re_2(out_re_2), .out_im_2(out_im_2)
        , .in_re_3(in_re_3), .in_im_3(in_im_3), .out_re_3(out_re_3), .out_im_3(out_im_3)
        , .in_re_4(in_re_4), .in_im_4(in_im_4), .out_re_4(out_re_4), .out_im_4(out_im_4)
        , .in_re_5(in_re_5), .in_im_5(in_im_5), .out_re_5(out_re_5), .out_im_5(out_im_5)
        , .in_re_6(in_re_6), .in_im_6(in_im_6), .out_re_6(out_re_6), .out_im_6(out_im_6)
        , .in_re_7(in_re_7), .in_im_7(in_im_7), .out_re_7(out_re_7), .out_im_7(out_im_7)
    );
    integer errors = 0;
    initial begin
        repeat (2) @(posedge clk); rst = 0;
        @(negedge clk); start = 1;
        in_re_0 = 256; in_im_0 = 0;
        in_re_1 = 0; in_im_1 = 0;
        in_re_2 = 0; in_im_2 = 0;
        in_re_3 = 0; in_im_3 = 0;
        in_re_4 = 0; in_im_4 = 0;
        in_re_5 = 0; in_im_5 = 0;
        in_re_6 = 0; in_im_6 = 0;
        in_re_7 = 0; in_im_7 = 0;
        @(posedge clk);
        @(negedge clk); start = 0;
        repeat (3) @(posedge clk); #1;
        if (!done) begin $display("FAIL: done not asserted"); errors = errors + 1; end
        if (out_re_0 !== 32 || out_im_0 !== 0) begin
            $display("FAIL: bin 0 got (%0d,%0d) expected (32,0)", out_re_0, out_im_0);
            errors = errors + 1;
        end
        if (out_re_1 !== 32 || out_im_1 !== 0) begin
            $display("FAIL: bin 1 got (%0d,%0d) expected (32,0)", out_re_1, out_im_1);
            errors = errors + 1;
        end
        if (out_re_2 !== 32 || out_im_2 !== 0) begin
            $display("FAIL: bin 2 got (%0d,%0d) expected (32,0)", out_re_2, out_im_2);
            errors = errors + 1;
        end
        if (out_re_3 !== 32 || out_im_3 !== 0) begin
            $display("FAIL: bin 3 got (%0d,%0d) expected (32,0)", out_re_3, out_im_3);
            errors = errors + 1;
        end
        if (out_re_4 !== 32 || out_im_4 !== 0) begin
            $display("FAIL: bin 4 got (%0d,%0d) expected (32,0)", out_re_4, out_im_4);
            errors = errors + 1;
        end
        if (out_re_5 !== 32 || out_im_5 !== 0) begin
            $display("FAIL: bin 5 got (%0d,%0d) expected (32,0)", out_re_5, out_im_5);
            errors = errors + 1;
        end
        if (out_re_6 !== 32 || out_im_6 !== 0) begin
            $display("FAIL: bin 6 got (%0d,%0d) expected (32,0)", out_re_6, out_im_6);
            errors = errors + 1;
        end
        if (out_re_7 !== 32 || out_im_7 !== 0) begin
            $display("FAIL: bin 7 got (%0d,%0d) expected (32,0)", out_re_7, out_im_7);
            errors = errors + 1;
        end
        @(negedge clk); start = 1;
        in_re_0 = 128; in_im_0 = 0;
        in_re_1 = 128; in_im_1 = 0;
        in_re_2 = 128; in_im_2 = 0;
        in_re_3 = 128; in_im_3 = 0;
        in_re_4 = 128; in_im_4 = 0;
        in_re_5 = 128; in_im_5 = 0;
        in_re_6 = 128; in_im_6 = 0;
        in_re_7 = 128; in_im_7 = 0;
        @(posedge clk);
        @(negedge clk); start = 0;
        repeat (3) @(posedge clk); #1;
        if (!done) begin $display("FAIL: done not asserted"); errors = errors + 1; end
        if (out_re_0 !== 125 || out_im_0 !== 0) begin
            $display("FAIL: bin 0 got (%0d,%0d) expected (125,0)", out_re_0, out_im_0);
            errors = errors + 1;
        end
        if (out_re_1 !== 0 || out_im_1 !== 0) begin
            $display("FAIL: bin 1 got (%0d,%0d) expected (0,0)", out_re_1, out_im_1);
            errors = errors + 1;
        end
        if (out_re_2 !== 0 || out_im_2 !== 0) begin
            $display("FAIL: bin 2 got (%0d,%0d) expected (0,0)", out_re_2, out_im_2);
            errors = errors + 1;
        end
        if (out_re_3 !== 0 || out_im_3 !== 0) begin
            $display("FAIL: bin 3 got (%0d,%0d) expected (0,0)", out_re_3, out_im_3);
            errors = errors + 1;
        end
        if (out_re_4 !== 0 || out_im_4 !== 0) begin
            $display("FAIL: bin 4 got (%0d,%0d) expected (0,0)", out_re_4, out_im_4);
            errors = errors + 1;
        end
        if (out_re_5 !== 0 || out_im_5 !== 0) begin
            $display("FAIL: bin 5 got (%0d,%0d) expected (0,0)", out_re_5, out_im_5);
            errors = errors + 1;
        end
        if (out_re_6 !== 0 || out_im_6 !== 0) begin
            $display("FAIL: bin 6 got (%0d,%0d) expected (0,0)", out_re_6, out_im_6);
            errors = errors + 1;
        end
        if (out_re_7 !== 0 || out_im_7 !== 0) begin
            $display("FAIL: bin 7 got (%0d,%0d) expected (0,0)", out_re_7, out_im_7);
            errors = errors + 1;
        end
        if (errors == 0) $display("PASS: hdlgen_fft8_demo (2 frames)");
        else begin $display("FAIL: %0d errors", errors); $fatal(1); end
        $finish;
    end
endmodule
