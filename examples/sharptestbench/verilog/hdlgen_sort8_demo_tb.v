`timescale 1ns/1ps
module hdlgen_sort8_demo_tb;
    reg clk = 0; reg rst = 1; reg in_valid = 0;
    reg signed [15:0] in_0 = 0;
    reg signed [15:0] in_1 = 0;
    reg signed [15:0] in_2 = 0;
    reg signed [15:0] in_3 = 0;
    reg signed [15:0] in_4 = 0;
    reg signed [15:0] in_5 = 0;
    reg signed [15:0] in_6 = 0;
    reg signed [15:0] in_7 = 0;
    wire out_valid;
    wire signed [15:0] out_0;
    wire signed [15:0] out_1;
    wire signed [15:0] out_2;
    wire signed [15:0] out_3;
    wire signed [15:0] out_4;
    wire signed [15:0] out_5;
    wire signed [15:0] out_6;
    wire signed [15:0] out_7;
    always #5 clk = ~clk;
    hdlgen_sort8_demo dut (.clk(clk), .rst(rst), .in_valid(in_valid), .out_valid(out_valid)
        , .in_0(in_0), .out_0(out_0)
        , .in_1(in_1), .out_1(out_1)
        , .in_2(in_2), .out_2(out_2)
        , .in_3(in_3), .out_3(out_3)
        , .in_4(in_4), .out_4(out_4)
        , .in_5(in_5), .out_5(out_5)
        , .in_6(in_6), .out_6(out_6)
        , .in_7(in_7), .out_7(out_7)
    );
    integer errors = 0;
    initial begin
        repeat (2) @(posedge clk); rst = 0;
        @(negedge clk); in_valid = 1;
        in_0 = 8;
        in_1 = 7;
        in_2 = 6;
        in_3 = 5;
        in_4 = 4;
        in_5 = 3;
        in_6 = 2;
        in_7 = 1;
        @(posedge clk);
        @(negedge clk); in_valid = 0;
        repeat (5) @(posedge clk);
        #1;
        if (!out_valid) begin $display("FAIL: out_valid not asserted"); errors = errors + 1; end
        if (out_0 !== 1) begin $display("FAIL: out_0=%0d expected=1", out_0); errors = errors + 1; end
        if (out_1 !== 2) begin $display("FAIL: out_1=%0d expected=2", out_1); errors = errors + 1; end
        if (out_2 !== 3) begin $display("FAIL: out_2=%0d expected=3", out_2); errors = errors + 1; end
        if (out_3 !== 4) begin $display("FAIL: out_3=%0d expected=4", out_3); errors = errors + 1; end
        if (out_4 !== 5) begin $display("FAIL: out_4=%0d expected=5", out_4); errors = errors + 1; end
        if (out_5 !== 6) begin $display("FAIL: out_5=%0d expected=6", out_5); errors = errors + 1; end
        if (out_6 !== 7) begin $display("FAIL: out_6=%0d expected=7", out_6); errors = errors + 1; end
        if (out_7 !== 8) begin $display("FAIL: out_7=%0d expected=8", out_7); errors = errors + 1; end
        @(negedge clk); in_valid = 1;
        in_0 = -4;
        in_1 = -3;
        in_2 = -2;
        in_3 = -1;
        in_4 = 0;
        in_5 = 1;
        in_6 = 2;
        in_7 = 3;
        @(posedge clk);
        @(negedge clk); in_valid = 0;
        repeat (5) @(posedge clk);
        #1;
        if (!out_valid) begin $display("FAIL: out_valid not asserted"); errors = errors + 1; end
        if (out_0 !== -4) begin $display("FAIL: out_0=%0d expected=-4", out_0); errors = errors + 1; end
        if (out_1 !== -3) begin $display("FAIL: out_1=%0d expected=-3", out_1); errors = errors + 1; end
        if (out_2 !== -2) begin $display("FAIL: out_2=%0d expected=-2", out_2); errors = errors + 1; end
        if (out_3 !== -1) begin $display("FAIL: out_3=%0d expected=-1", out_3); errors = errors + 1; end
        if (out_4 !== 0) begin $display("FAIL: out_4=%0d expected=0", out_4); errors = errors + 1; end
        if (out_5 !== 1) begin $display("FAIL: out_5=%0d expected=1", out_5); errors = errors + 1; end
        if (out_6 !== 2) begin $display("FAIL: out_6=%0d expected=2", out_6); errors = errors + 1; end
        if (out_7 !== 3) begin $display("FAIL: out_7=%0d expected=3", out_7); errors = errors + 1; end
        @(negedge clk); in_valid = 1;
        in_0 = 0;
        in_1 = 5;
        in_2 = 10;
        in_3 = 0;
        in_4 = 5;
        in_5 = 10;
        in_6 = 0;
        in_7 = 5;
        @(posedge clk);
        @(negedge clk); in_valid = 0;
        repeat (5) @(posedge clk);
        #1;
        if (!out_valid) begin $display("FAIL: out_valid not asserted"); errors = errors + 1; end
        if (out_0 !== 0) begin $display("FAIL: out_0=%0d expected=0", out_0); errors = errors + 1; end
        if (out_1 !== 0) begin $display("FAIL: out_1=%0d expected=0", out_1); errors = errors + 1; end
        if (out_2 !== 0) begin $display("FAIL: out_2=%0d expected=0", out_2); errors = errors + 1; end
        if (out_3 !== 5) begin $display("FAIL: out_3=%0d expected=5", out_3); errors = errors + 1; end
        if (out_4 !== 5) begin $display("FAIL: out_4=%0d expected=5", out_4); errors = errors + 1; end
        if (out_5 !== 5) begin $display("FAIL: out_5=%0d expected=5", out_5); errors = errors + 1; end
        if (out_6 !== 10) begin $display("FAIL: out_6=%0d expected=10", out_6); errors = errors + 1; end
        if (out_7 !== 10) begin $display("FAIL: out_7=%0d expected=10", out_7); errors = errors + 1; end
        @(negedge clk); in_valid = 1;
        in_0 = 67;
        in_1 = -144;
        in_2 = -150;
        in_3 = 9;
        in_4 = -133;
        in_5 = -95;
        in_6 = 89;
        in_7 = 5;
        @(posedge clk);
        @(negedge clk); in_valid = 0;
        repeat (5) @(posedge clk);
        #1;
        if (!out_valid) begin $display("FAIL: out_valid not asserted"); errors = errors + 1; end
        if (out_0 !== -150) begin $display("FAIL: out_0=%0d expected=-150", out_0); errors = errors + 1; end
        if (out_1 !== -144) begin $display("FAIL: out_1=%0d expected=-144", out_1); errors = errors + 1; end
        if (out_2 !== -133) begin $display("FAIL: out_2=%0d expected=-133", out_2); errors = errors + 1; end
        if (out_3 !== -95) begin $display("FAIL: out_3=%0d expected=-95", out_3); errors = errors + 1; end
        if (out_4 !== 5) begin $display("FAIL: out_4=%0d expected=5", out_4); errors = errors + 1; end
        if (out_5 !== 9) begin $display("FAIL: out_5=%0d expected=9", out_5); errors = errors + 1; end
        if (out_6 !== 67) begin $display("FAIL: out_6=%0d expected=67", out_6); errors = errors + 1; end
        if (out_7 !== 89) begin $display("FAIL: out_7=%0d expected=89", out_7); errors = errors + 1; end
        @(negedge clk); in_valid = 1;
        in_0 = -131;
        in_1 = 104;
        in_2 = -107;
        in_3 = -98;
        in_4 = 2;
        in_5 = -72;
        in_6 = -48;
        in_7 = -96;
        @(posedge clk);
        @(negedge clk); in_valid = 0;
        repeat (5) @(posedge clk);
        #1;
        if (!out_valid) begin $display("FAIL: out_valid not asserted"); errors = errors + 1; end
        if (out_0 !== -131) begin $display("FAIL: out_0=%0d expected=-131", out_0); errors = errors + 1; end
        if (out_1 !== -107) begin $display("FAIL: out_1=%0d expected=-107", out_1); errors = errors + 1; end
        if (out_2 !== -98) begin $display("FAIL: out_2=%0d expected=-98", out_2); errors = errors + 1; end
        if (out_3 !== -96) begin $display("FAIL: out_3=%0d expected=-96", out_3); errors = errors + 1; end
        if (out_4 !== -72) begin $display("FAIL: out_4=%0d expected=-72", out_4); errors = errors + 1; end
        if (out_5 !== -48) begin $display("FAIL: out_5=%0d expected=-48", out_5); errors = errors + 1; end
        if (out_6 !== 2) begin $display("FAIL: out_6=%0d expected=2", out_6); errors = errors + 1; end
        if (out_7 !== 104) begin $display("FAIL: out_7=%0d expected=104", out_7); errors = errors + 1; end
        @(negedge clk); in_valid = 1;
        in_0 = 6;
        in_1 = -186;
        in_2 = 125;
        in_3 = 30;
        in_4 = -42;
        in_5 = -140;
        in_6 = -164;
        in_7 = 82;
        @(posedge clk);
        @(negedge clk); in_valid = 0;
        repeat (5) @(posedge clk);
        #1;
        if (!out_valid) begin $display("FAIL: out_valid not asserted"); errors = errors + 1; end
        if (out_0 !== -186) begin $display("FAIL: out_0=%0d expected=-186", out_0); errors = errors + 1; end
        if (out_1 !== -164) begin $display("FAIL: out_1=%0d expected=-164", out_1); errors = errors + 1; end
        if (out_2 !== -140) begin $display("FAIL: out_2=%0d expected=-140", out_2); errors = errors + 1; end
        if (out_3 !== -42) begin $display("FAIL: out_3=%0d expected=-42", out_3); errors = errors + 1; end
        if (out_4 !== 6) begin $display("FAIL: out_4=%0d expected=6", out_4); errors = errors + 1; end
        if (out_5 !== 30) begin $display("FAIL: out_5=%0d expected=30", out_5); errors = errors + 1; end
        if (out_6 !== 82) begin $display("FAIL: out_6=%0d expected=82", out_6); errors = errors + 1; end
        if (out_7 !== 125) begin $display("FAIL: out_7=%0d expected=125", out_7); errors = errors + 1; end
        if (errors == 0) $display("PASS: hdlgen_sort8_demo (6 vectors)");
        else begin $display("FAIL: %0d errors", errors); $fatal(1); end
        $finish;
    end
endmodule
